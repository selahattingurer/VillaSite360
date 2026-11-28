using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Entities;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Application.Features.Accounts;

public record AccountSummaryDto(long AccountId, string AccountNo, string Name, AccountType AccountType,
    string? OwnerOrTenant, decimal OpeningBalance, decimal Balance, decimal TotalDebit, decimal TotalCredit);

public record StatementLineDto(long Id, DateTime Date, string TypeCode, string TypeName, string Description,
    decimal Debit, decimal Credit, decimal Balance, string? Reference);

public record StatementDto(long AccountId, string AccountNo, string Name, string VillaNo, string? OwnerOrTenant,
    DateTime StartDate, DateTime EndDate, decimal OpeningBalance, decimal TotalDebit, decimal TotalCredit,
    decimal ClosingBalance, IReadOnlyList<StatementLineDto> Lines);

public record CreateManualTransactionRequest(long AccountId, string TransactionTypeCode, decimal Amount,
    DateTime? TransactionDate, string Description, bool IsDebit = true);

public interface IAccountService
{
    Task<IReadOnlyList<AccountSummaryDto>> GetVillaAccountsAsync(long villaId, CancellationToken ct = default);
    Task<StatementDto> GetVillaStatementAsync(long villaId, DateTime? start, DateTime? end, CancellationToken ct = default);
    Task<StatementDto> GetAccountStatementAsync(long accountId, DateTime? start, DateTime? end, CancellationToken ct = default);
    Task<StatementLineDto> CreateManualTransactionAsync(CreateManualTransactionRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<TransactionType>> GetTransactionTypesAsync(CancellationToken ct = default);
}

public class AccountService : IAccountService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public AccountService(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }

    public async Task<IReadOnlyList<AccountSummaryDto>> GetVillaAccountsAsync(long villaId, CancellationToken ct = default)
    {
        var villa = await _db.Villas.AsNoTracking().FirstOrDefaultAsync(v => v.VillaId == villaId, ct)
                    ?? throw AppException.NotFound("Villa bulunamadı.");
        EnsureVilla(villa);

        var accounts = await _db.Accounts.AsNoTracking()
            .Where(a => a.VillaId == villaId)
            .Select(a => new
            {
                a.AccountId, a.AccountNo, a.Name, a.AccountType, a.OpeningBalance,
                OwnerName = a.Owner!.FullName, TenantName = a.Tenant!.FullName,
                Debit = a.Transactions.Sum(t => (double)t.DebitAmount),
                Credit = a.Transactions.Sum(t => (double)t.CreditAmount)
            }).ToListAsync(ct);

        return accounts.Select(a => new AccountSummaryDto(a.AccountId, a.AccountNo, a.Name, a.AccountType,
            a.OwnerName ?? a.TenantName, a.OpeningBalance,
            a.OpeningBalance + (decimal)a.Debit - (decimal)a.Credit, (decimal)a.Debit, (decimal)a.Credit)).ToList();
    }

    public async Task<StatementDto> GetVillaStatementAsync(long villaId, DateTime? start, DateTime? end, CancellationToken ct = default)
    {
        var villa = await _db.Villas.AsNoTracking().FirstOrDefaultAsync(v => v.VillaId == villaId, ct)
                    ?? throw AppException.NotFound("Villa bulunamadı.");
        EnsureVilla(villa);

        var account = await _db.Accounts.AsNoTracking()
            .Where(a => a.VillaId == villaId && a.AccountType == AccountType.Villa)
            .OrderBy(a => a.AccountId).FirstOrDefaultAsync(ct)
            ?? await _db.Accounts.AsNoTracking().Where(a => a.VillaId == villaId).OrderBy(a => a.AccountId).FirstOrDefaultAsync(ct)
            ?? throw AppException.NotFound("Villa cari hesabı bulunamadı.");

        return await BuildStatementAsync(account, start, end, ct);
    }

    public async Task<StatementDto> GetAccountStatementAsync(long accountId, DateTime? start, DateTime? end, CancellationToken ct = default)
    {
        var account = await _db.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.AccountId == accountId, ct)
                      ?? throw AppException.NotFound("Cari hesap bulunamadı.");
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && account.SiteId != _user.SiteId)
            throw AppException.Forbidden("Bu hesaba erişim yetkiniz yok.");
        return await BuildStatementAsync(account, start, end, ct);
    }

    private async Task<StatementDto> BuildStatementAsync(Account account, DateTime? start, DateTime? end, CancellationToken ct)
    {
        var startDate = (start ?? new DateTime(DateTime.UtcNow.Year, 1, 1)).Date;
        var endDate = (end ?? DateTime.UtcNow).Date.AddDays(1).AddSeconds(-1);
        if (endDate < startDate) throw new AppException("Bitiş tarihi başlangıçtan önce olamaz.");

        var previous = await _db.AccountTransactions.AsNoTracking()
            .Where(t => t.AccountId == account.AccountId && t.TransactionDate < startDate)
            .GroupBy(t => t.AccountId)
            .Select(g => new { Debit = g.Sum(x => (double)x.DebitAmount), Credit = g.Sum(x => (double)x.CreditAmount) })
            .FirstOrDefaultAsync(ct);

        var opening = account.OpeningBalance + (decimal)(previous?.Debit ?? 0) - (decimal)(previous?.Credit ?? 0);

        var txns = await _db.AccountTransactions.AsNoTracking()
            .Include(t => t.TransactionType)
            .Where(t => t.AccountId == account.AccountId && t.TransactionDate >= startDate && t.TransactionDate <= endDate)
            .OrderBy(t => t.TransactionDate).ThenBy(t => t.AccountTransactionId)
            .ToListAsync(ct);

        var lines = new List<StatementLineDto>();
        var running = opening;
        foreach (var t in txns)
        {
            running += t.DebitAmount - t.CreditAmount;
            var reference = t.CollectionId is not null ? $"TAH-{t.CollectionId}" : t.DueId is not null ? $"BORC-{t.DueId}" : null;
            lines.Add(new StatementLineDto(t.AccountTransactionId, t.TransactionDate, t.TransactionType?.Code ?? "",
                t.TransactionType?.Name ?? "", t.Description ?? "", t.DebitAmount, t.CreditAmount, running, reference));
        }

        var villaNo = account.VillaId is null ? "" : await _db.Villas.Where(v => v.VillaId == account.VillaId).Select(v => v.VillaNo).FirstOrDefaultAsync(ct) ?? "";
        var resident = account.OwnerId is not null
            ? await _db.Owners.Where(o => o.OwnerId == account.OwnerId).Select(o => o.FullName).FirstOrDefaultAsync(ct)
            : account.TenantId is not null
                ? await _db.Tenants.Where(t => t.TenantId == account.TenantId).Select(t => t.FullName).FirstOrDefaultAsync(ct)
                : null;

        return new StatementDto(account.AccountId, account.AccountNo, account.Name, villaNo, resident,
            startDate, endDate, opening, lines.Sum(l => l.Debit), lines.Sum(l => l.Credit), running, lines);
    }

    public async Task<StatementLineDto> CreateManualTransactionAsync(CreateManualTransactionRequest r, CancellationToken ct = default)
    {
        if (r.Amount <= 0) throw new AppException("Tutar 0'dan büyük olmalıdır.");
        var account = await _db.Accounts.FirstOrDefaultAsync(a => a.AccountId == r.AccountId, ct)
                      ?? throw AppException.NotFound("Cari hesap bulunamadı.");
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && account.SiteId != _user.SiteId)
            throw AppException.Forbidden("Bu hesaba erişim yetkiniz yok.");

        var type = await _db.TransactionTypes.FirstOrDefaultAsync(t => t.Code == r.TransactionTypeCode, ct)
                   ?? throw AppException.NotFound("İşlem türü bulunamadı.");

        var tx = new AccountTransaction
        {
            SiteId = account.SiteId, AccountId = account.AccountId, TransactionTypeId = type.TransactionTypeId,
            TransactionDate = r.TransactionDate ?? DateTime.UtcNow,
            DebitAmount = r.IsDebit ? r.Amount : 0, CreditAmount = r.IsDebit ? 0 : r.Amount,
            Description = r.Description, CreatedUserId = _user.UserId
        };
        _db.AccountTransactions.Add(tx);
        await _db.SaveChangesAsync(ct);

        var running = account.OpeningBalance + (decimal)await _db.AccountTransactions.AsNoTracking()
            .Where(t => t.AccountId == account.AccountId).SumAsync(t => (double)(t.DebitAmount - t.CreditAmount), ct);

        return new StatementLineDto(tx.AccountTransactionId, tx.TransactionDate, type.Code, type.Name,
            tx.Description ?? "", tx.DebitAmount, tx.CreditAmount, running, null);
    }

    public async Task<IReadOnlyList<TransactionType>> GetTransactionTypesAsync(CancellationToken ct = default)
        => await _db.TransactionTypes.AsNoTracking().Where(t => !t.IsDeleted).OrderBy(t => t.Code).ToListAsync(ct);

    private void EnsureVilla(Villa villa)
    {
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && villa.SiteId != _user.SiteId)
            throw AppException.Forbidden("Bu villaya erişim yetkiniz yok.");
        if (_user.VillaId is > 0 && villa.VillaId != _user.VillaId)
            throw AppException.Forbidden("Yalnızca kendi villanızın carisini görüntüleyebilirsiniz.");
    }
}
