using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Entities;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Application.Features.Collections;

public class CollectionFilter : PageRequest
{
    public long? SiteId { get; set; }
    public long? VillaId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public CollectionStatus? Status { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public string? Search { get; set; }
}

public record CollectionAllocationDto(long DueId, string Description, string Period, decimal Amount);
public record CollectionListItemDto(long CollectionId, string ReceiptNo, long VillaId, string VillaNo, string? BlockName,
    decimal Amount, DateTime CollectionDate, PaymentMethod PaymentMethod, CollectionStatus Status, string? Description,
    int AllocationCount);
public record CollectionDetailDto(long CollectionId, string ReceiptNo, long VillaId, string VillaNo, string? BlockName,
    long AccountId, string AccountNo, decimal Amount, DateTime CollectionDate, PaymentMethod PaymentMethod,
    CollectionStatus Status, string? Description, DateTime? CancelledDate, string? CancelReason,
    IReadOnlyList<CollectionAllocationDto> Allocations, decimal UnallocatedAmount);

public record AllocationRequest(long DueId, decimal Amount);
public record CreateCollectionRequest(long VillaId, decimal Amount, DateTime? CollectionDate = null,
    PaymentMethod PaymentMethod = PaymentMethod.Cash, string? Description = null, long? CashAccountId = null,
    long? BankAccountId = null, List<AllocationRequest>? Allocations = null, string? IdempotencyKey = null);

public record CancelCollectionRequest(string Reason);

public interface ICollectionService
{
    Task<PagedResult<CollectionListItemDto>> GetListAsync(CollectionFilter filter, CancellationToken ct = default);
    Task<CollectionDetailDto> GetAsync(long id, CancellationToken ct = default);
    Task<CollectionDetailDto> CreateAsync(CreateCollectionRequest request, CancellationToken ct = default);
    Task<CollectionDetailDto> CancelAsync(long id, CancelCollectionRequest request, CancellationToken ct = default);
}

public class CollectionService : ICollectionService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public CollectionService(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }

    public async Task<PagedResult<CollectionListItemDto>> GetListAsync(CollectionFilter f, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(f.SiteId, _user);
        var q = _db.Collections.AsNoTracking().Where(c => c.SiteId == siteId);
        if (_user.VillaId is > 0) q = q.Where(c => c.VillaId == _user.VillaId);
        if (f.VillaId is > 0) q = q.Where(c => c.VillaId == f.VillaId);
        if (f.StartDate.HasValue) q = q.Where(c => c.CollectionDate >= f.StartDate.Value.Date);
        if (f.EndDate.HasValue) q = q.Where(c => c.CollectionDate <= f.EndDate.Value.Date.AddDays(1).AddSeconds(-1));
        if (f.Status.HasValue) q = q.Where(c => c.Status == f.Status);
        if (f.PaymentMethod.HasValue) q = q.Where(c => c.PaymentMethod == f.PaymentMethod);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim().ToLower();
            q = q.Where(c => c.ReceiptNo.ToLower().Contains(s) || c.Villa!.VillaNo.ToLower().Contains(s));
        }
        q = q.OrderByDescending(c => c.CollectionDate).ThenByDescending(c => c.CollectionId);

        var total = await q.CountAsync(ct);
        var items = await q.Skip(f.Skip).Take(f.PageSize).Select(c => new CollectionListItemDto(
            c.CollectionId, c.ReceiptNo, c.VillaId, c.Villa!.VillaNo, c.Villa.Block!.Name, c.Amount, c.CollectionDate,
            c.PaymentMethod, c.Status, c.Description, c.Allocations.Count)).ToListAsync(ct);

        return new PagedResult<CollectionListItemDto> { Items = items, Page = f.Page, PageSize = f.PageSize, TotalCount = total };
    }

    public async Task<CollectionDetailDto> GetAsync(long id, CancellationToken ct = default)
    {
        var c = await _db.Collections.AsNoTracking()
            .Include(x => x.Villa).ThenInclude(v => v!.Block)
            .Include(x => x.Account)
            .Include(x => x.Allocations).ThenInclude(a => a.Due)
            .FirstOrDefaultAsync(x => x.CollectionId == id, ct) ?? throw AppException.NotFound("Tahsilat bulunamadı.");
        EnsureSite(c.SiteId);

        var allocations = c.Allocations.Select(a => new CollectionAllocationDto(a.DueId,
            a.Due?.Description ?? "", a.Due?.Period ?? "", a.Amount)).ToList();

        return new CollectionDetailDto(c.CollectionId, c.ReceiptNo, c.VillaId, c.Villa?.VillaNo ?? "", c.Villa?.Block?.Name,
            c.AccountId, c.Account?.AccountNo ?? "", c.Amount, c.CollectionDate, c.PaymentMethod, c.Status,
            c.Description, c.CancelledDate, c.CancelReason, allocations, c.Amount - allocations.Sum(a => a.Amount));
    }

    public async Task<CollectionDetailDto> CreateAsync(CreateCollectionRequest r, CancellationToken ct = default)
    {
        if (r.Amount <= 0) throw new AppException("Tahsilat tutarı 0'dan büyük olmalıdır.", 400,
            new() { ["amount"] = new[] { "Tahsilat tutarı 0'dan büyük olmalıdır." } });

        var villa = await _db.Villas.Include(v => v.Block).FirstOrDefaultAsync(v => v.VillaId == r.VillaId, ct)
                    ?? throw AppException.NotFound("Villa bulunamadı.");
        EnsureSite(villa.SiteId);

        if (!string.IsNullOrWhiteSpace(r.IdempotencyKey))
        {
            var existing = await _db.Collections.FirstOrDefaultAsync(c => c.IdempotencyKey == r.IdempotencyKey && c.SiteId == villa.SiteId, ct);
            if (existing is not null) return await GetAsync(existing.CollectionId, ct);
        }

        var account = await _db.Accounts.FirstOrDefaultAsync(a => a.VillaId == r.VillaId && a.AccountType == AccountType.Villa, ct)
                      ?? throw AppException.NotFound("Villa cari hesabı bulunamadı.");

        var collectionDate = r.CollectionDate ?? DateTime.UtcNow;
        var receiptNo = await GenerateReceiptNoAsync(villa.SiteId, collectionDate, ct);

        var type = await _db.TransactionTypes.FirstOrDefaultAsync(t => t.Code == "TAHSILAT", ct)
                   ?? throw new AppException("TAHSILAT işlem türü tanımlı değil.");

        var collection = new Collection
        {
            SiteId = villa.SiteId, VillaId = villa.VillaId, AccountId = account.AccountId,
            CashAccountId = r.PaymentMethod == PaymentMethod.Cash ? r.CashAccountId : null,
            BankAccountId = r.PaymentMethod != PaymentMethod.Cash ? r.BankAccountId : null,
            ReceiptNo = receiptNo, CollectionDate = collectionDate, Amount = r.Amount,
            PaymentMethod = r.PaymentMethod, Description = r.Description,
            IdempotencyKey = r.IdempotencyKey, CreatedUserId = _user.UserId
        };
        _db.Collections.Add(collection);
        await _db.SaveChangesAsync(ct);

        var openDues = await _db.Dues.Where(d => d.VillaId == r.VillaId &&
                (d.Status == DueStatus.Open || d.Status == DueStatus.PartiallyPaid))
            .OrderBy(d => d.DueDate).ThenBy(d => d.DueId).ToListAsync(ct);

        var remaining = r.Amount;

        // Kullanıcı seçimi (manuel dağıtım) önceliklidir, kalan tutar FIFO ile dağıtılır.
        if (r.Allocations is { Count: > 0 })
        {
            foreach (var a in r.Allocations.Where(x => x.Amount > 0))
            {
                var due = openDues.FirstOrDefault(d => d.DueId == a.DueId);
                if (due is null) continue;
                var max = due.Amount + due.InterestAmount - due.PaidAmount;
                var amount = Math.Min(a.Amount, Math.Min(max, remaining));
                if (amount <= 0) continue;
                await AllocateAsync(collection, due, amount, ct);
                remaining -= amount;
            }
        }

        if (remaining > 0)
        {
            foreach (var due in openDues)
            {
                if (remaining <= 0) break;
                var max = due.Amount + due.InterestAmount - due.PaidAmount;
                if (max <= 0) continue;
                var amount = Math.Min(max, remaining);
                await AllocateAsync(collection, due, amount, ct);
                remaining -= amount;
            }
        }

        _db.AccountTransactions.Add(new AccountTransaction
        {
            SiteId = villa.SiteId, AccountId = account.AccountId, TransactionTypeId = type.TransactionTypeId,
            TransactionDate = collectionDate, DebitAmount = 0, CreditAmount = r.Amount,
            Description = $"Tahsilat {receiptNo}" + (remaining > 0 ? $" (avans: {remaining:0.00} TL)" : ""),
            CollectionId = collection.CollectionId, IdempotencyKey = r.IdempotencyKey, CreatedUserId = _user.UserId
        });

        await _db.SaveChangesAsync(ct);
        return await GetAsync(collection.CollectionId, ct);
    }

    private async Task AllocateAsync(Collection collection, Due due, decimal amount, CancellationToken ct)
    {
        due.PaidAmount += amount;
        due.Status = due.PaidAmount >= due.Amount + due.InterestAmount - 0.01m
            ? DueStatus.Paid
            : DueStatus.PartiallyPaid;
        due.UpdatedDate = DateTime.UtcNow;
        due.UpdatedUserId = _user.UserId;

        _db.CollectionAllocations.Add(new CollectionAllocation
        {
            CollectionId = collection.CollectionId, DueId = due.DueId, Amount = amount, CreatedUserId = _user.UserId
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<CollectionDetailDto> CancelAsync(long id, CancelCollectionRequest r, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(r.Reason)) throw new AppException("İptal gerekçesi zorunludur.");

        var collection = await _db.Collections.Include(c => c.Allocations)
            .FirstOrDefaultAsync(c => c.CollectionId == id, ct) ?? throw AppException.NotFound("Tahsilat bulunamadı.");
        EnsureSite(collection.SiteId);
        if (collection.Status == CollectionStatus.Cancelled) throw AppException.Conflict("Tahsilat zaten iptal edilmiş.");

        await using var tx = await _db.BeginTransactionAsync(ct);
        try
        {
            foreach (var alloc in collection.Allocations)
            {
                var due = await _db.Dues.FirstOrDefaultAsync(d => d.DueId == alloc.DueId, ct);
                if (due is null) continue;
                due.PaidAmount = Math.Max(0, due.PaidAmount - alloc.Amount);
                due.Status = due.PaidAmount <= 0.01m ? DueStatus.Open
                    : due.PaidAmount >= due.Amount + due.InterestAmount - 0.01m ? DueStatus.Paid : DueStatus.PartiallyPaid;
                due.UpdatedDate = DateTime.UtcNow;
            }

            var reverseType = await _db.TransactionTypes.FirstOrDefaultAsync(t => t.Code == "IADE", ct)
                              ?? await _db.TransactionTypes.FirstOrDefaultAsync(t => t.Code == "TAHSILAT", ct)
                              ?? throw new AppException("İade işlem türü tanımlı değil.");

            _db.AccountTransactions.Add(new AccountTransaction
            {
                SiteId = collection.SiteId, AccountId = collection.AccountId, TransactionTypeId = reverseType.TransactionTypeId,
                TransactionDate = DateTime.UtcNow, DebitAmount = collection.Amount, CreditAmount = 0,
                Description = $"Tahsilat iptali {collection.ReceiptNo} - {r.Reason}", CollectionId = collection.CollectionId,
                CreatedUserId = _user.UserId
            });

            collection.Status = CollectionStatus.Cancelled;
            collection.CancelledDate = DateTime.UtcNow;
            collection.CancelReason = r.Reason;
            collection.CancelledByUserId = _user.UserId;
            collection.UpdatedDate = DateTime.UtcNow;
            collection.UpdatedUserId = _user.UserId;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }

        return await GetAsync(id, ct);
    }

    private async Task<string> GenerateReceiptNoAsync(long siteId, DateTime date, CancellationToken ct)
    {
        var prefix = $"THS-{date:yyyy}-";
        var count = await _db.Collections.CountAsync(c => c.SiteId == siteId && c.ReceiptNo.StartsWith(prefix), ct);
        return $"{prefix}{count + 1:000000}";
    }

    private void EnsureSite(long siteId)
    {
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && _user.SiteId != siteId)
            throw AppException.Forbidden("Bu siteye erişim yetkiniz yok.");
    }
}
