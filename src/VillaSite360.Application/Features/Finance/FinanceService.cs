using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Entities;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Application.Features.Finance;

public class FinanceFilter : PageRequest
{
    public long? SiteId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public long? CategoryId { get; set; }
    public string? Search { get; set; }
}

public record CashAccountDto(long CashAccountId, string Name, decimal OpeningBalance, decimal Balance, bool IsActive);
public record BankAccountDto(long BankAccountId, string BankName, string AccountName, string Iban, string Currency,
    decimal OpeningBalance, decimal Balance, bool IsActive);

public record IncomeListItemDto(long IncomeId, string CategoryName, DateTime IncomeDate, decimal Amount,
    PaymentMethod PaymentMethod, string? Description, string? ReceiptNo, string? VillaNo);

public record ExpenseListItemDto(long ExpenseId, string CategoryName, DateTime ExpenseDate, decimal Amount,
    PaymentMethod PaymentMethod, string? Vendor, string? InvoiceNo, string? Description);

public record CategoryDto(long Id, string Name, string Code);
public record CreateIncomeRequest(long IncomeCategoryId, DateTime? IncomeDate, decimal Amount, PaymentMethod PaymentMethod,
    string? Description, string? ReceiptNo, long? VillaId = null, long? CashAccountId = null, long? BankAccountId = null);
public record CreateExpenseRequest(long ExpenseCategoryId, DateTime? ExpenseDate, decimal Amount, PaymentMethod PaymentMethod,
    string? Vendor, string? InvoiceNo, string? Description, long? CashAccountId = null, long? BankAccountId = null);
public record CreateTransferRequest(FinancialAccountType FromType, long FromAccountId, FinancialAccountType ToType,
    long ToAccountId, decimal Amount, DateTime? TransferDate, string? Description);

public interface IFinanceService
{
    Task<IReadOnlyList<CashAccountDto>> GetCashAccountsAsync(long? siteId, CancellationToken ct = default);
    Task<IReadOnlyList<BankAccountDto>> GetBankAccountsAsync(long? siteId, CancellationToken ct = default);
    Task<IReadOnlyList<CategoryDto>> GetIncomeCategoriesAsync(long? siteId, CancellationToken ct = default);
    Task<IReadOnlyList<CategoryDto>> GetExpenseCategoriesAsync(long? siteId, CancellationToken ct = default);
    Task<PagedResult<IncomeListItemDto>> GetIncomesAsync(FinanceFilter filter, CancellationToken ct = default);
    Task<PagedResult<ExpenseListItemDto>> GetExpensesAsync(FinanceFilter filter, CancellationToken ct = default);
    Task<IncomeListItemDto> CreateIncomeAsync(CreateIncomeRequest request, CancellationToken ct = default);
    Task<ExpenseListItemDto> CreateExpenseAsync(CreateExpenseRequest request, CancellationToken ct = default);
    Task DeleteIncomeAsync(long id, CancellationToken ct = default);
    Task DeleteExpenseAsync(long id, CancellationToken ct = default);
    Task CreateTransferAsync(CreateTransferRequest request, CancellationToken ct = default);
    Task<IncomeCategory> CreateIncomeCategoryAsync(string name, string code, long? siteId, CancellationToken ct = default);
    Task<ExpenseCategory> CreateExpenseCategoryAsync(string name, string code, long? siteId, CancellationToken ct = default);
}

public class FinanceService : IFinanceService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public FinanceService(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }

    public async Task<IReadOnlyList<CashAccountDto>> GetCashAccountsAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var accounts = await _db.CashAccounts.AsNoTracking().Where(a => a.SiteId == resolved).ToListAsync(ct);
        var result = new List<CashAccountDto>();
        foreach (var a in accounts)
        {
            var income = (decimal)await _db.Incomes.Where(x => x.CashAccountId == a.CashAccountId)
                .SumAsync(x => (double)x.Amount, ct);
            var expense = (decimal)await _db.Expenses.Where(x => x.CashAccountId == a.CashAccountId)
                .SumAsync(x => (double)x.Amount, ct);
            var collections = (decimal)await _db.Collections.Where(x => x.CashAccountId == a.CashAccountId && x.Status == CollectionStatus.Active)
                .SumAsync(x => (double)x.Amount, ct);
            var outTransfer = (decimal)await _db.Transfers.Where(t => t.FromType == FinancialAccountType.Cash && t.FromAccountId == a.CashAccountId)
                .SumAsync(t => (double)t.Amount, ct);
            var inTransfer = (decimal)await _db.Transfers.Where(t => t.ToType == FinancialAccountType.Cash && t.ToAccountId == a.CashAccountId)
                .SumAsync(t => (double)t.Amount, ct);

            result.Add(new CashAccountDto(a.CashAccountId, a.Name, a.OpeningBalance,
                a.OpeningBalance + income + collections + inTransfer - expense - outTransfer, a.IsActive));
        }
        return result;
    }

    public async Task<IReadOnlyList<BankAccountDto>> GetBankAccountsAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var accounts = await _db.BankAccounts.AsNoTracking().Where(a => a.SiteId == resolved).ToListAsync(ct);
        var result = new List<BankAccountDto>();
        foreach (var a in accounts)
        {
            var income = (decimal)await _db.Incomes.Where(x => x.BankAccountId == a.BankAccountId).SumAsync(x => (double)x.Amount, ct);
            var expense = (decimal)await _db.Expenses.Where(x => x.BankAccountId == a.BankAccountId).SumAsync(x => (double)x.Amount, ct);
            var collections = (decimal)await _db.Collections.Where(x => x.BankAccountId == a.BankAccountId && x.Status == CollectionStatus.Active)
                .SumAsync(x => (double)x.Amount, ct);
            var outTransfer = (decimal)await _db.Transfers.Where(t => t.FromType == FinancialAccountType.Bank && t.FromAccountId == a.BankAccountId)
                .SumAsync(t => (double)t.Amount, ct);
            var inTransfer = (decimal)await _db.Transfers.Where(t => t.ToType == FinancialAccountType.Bank && t.ToAccountId == a.BankAccountId)
                .SumAsync(t => (double)t.Amount, ct);

            result.Add(new BankAccountDto(a.BankAccountId, a.BankName, a.AccountName, a.Iban, a.Currency, a.OpeningBalance,
                a.OpeningBalance + income + collections + inTransfer - expense - outTransfer, a.IsActive));
        }
        return result;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetIncomeCategoriesAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        return await _db.IncomeCategories.AsNoTracking().Where(c => c.SiteId == resolved).OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.IncomeCategoryId, c.Name, c.Code)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CategoryDto>> GetExpenseCategoriesAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        return await _db.ExpenseCategories.AsNoTracking().Where(c => c.SiteId == resolved).OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.ExpenseCategoryId, c.Name, c.Code)).ToListAsync(ct);
    }

    public async Task<PagedResult<IncomeListItemDto>> GetIncomesAsync(FinanceFilter f, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(f.SiteId, _user);
        var q = _db.Incomes.AsNoTracking().Where(i => i.SiteId == resolved);
        if (f.StartDate.HasValue) q = q.Where(i => i.IncomeDate >= f.StartDate.Value.Date);
        if (f.EndDate.HasValue) q = q.Where(i => i.IncomeDate <= f.EndDate.Value.Date.AddDays(1).AddSeconds(-1));
        if (f.CategoryId is > 0) q = q.Where(i => i.IncomeCategoryId == f.CategoryId);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim().ToLower();
            q = q.Where(i => (i.Description ?? "").ToLower().Contains(s) || i.Category!.Name.ToLower().Contains(s));
        }
        q = q.OrderByDescending(i => i.IncomeDate);
        var total = await q.CountAsync(ct);
        var items = await q.Skip(f.Skip).Take(f.PageSize).Select(i => new IncomeListItemDto(
            i.IncomeId, i.Category!.Name, i.IncomeDate, i.Amount, i.PaymentMethod, i.Description, i.ReceiptNo, i.Villa!.VillaNo)).ToListAsync(ct);
        return new PagedResult<IncomeListItemDto> { Items = items, Page = f.Page, PageSize = f.PageSize, TotalCount = total };
    }

    public async Task<PagedResult<ExpenseListItemDto>> GetExpensesAsync(FinanceFilter f, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(f.SiteId, _user);
        var q = _db.Expenses.AsNoTracking().Where(e => e.SiteId == resolved);
        if (f.StartDate.HasValue) q = q.Where(e => e.ExpenseDate >= f.StartDate.Value.Date);
        if (f.EndDate.HasValue) q = q.Where(e => e.ExpenseDate <= f.EndDate.Value.Date.AddDays(1).AddSeconds(-1));
        if (f.CategoryId is > 0) q = q.Where(e => e.ExpenseCategoryId == f.CategoryId);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim().ToLower();
            q = q.Where(e => (e.Description ?? "").ToLower().Contains(s) || (e.Vendor ?? "").ToLower().Contains(s)
                || e.Category!.Name.ToLower().Contains(s));
        }
        q = q.OrderByDescending(e => e.ExpenseDate);
        var total = await q.CountAsync(ct);
        var items = await q.Skip(f.Skip).Take(f.PageSize).Select(e => new ExpenseListItemDto(
            e.ExpenseId, e.Category!.Name, e.ExpenseDate, e.Amount, e.PaymentMethod, e.Vendor, e.InvoiceNo, e.Description)).ToListAsync(ct);
        return new PagedResult<ExpenseListItemDto> { Items = items, Page = f.Page, PageSize = f.PageSize, TotalCount = total };
    }

    public async Task<IncomeListItemDto> CreateIncomeAsync(CreateIncomeRequest r, CancellationToken ct = default)
    {
        if (r.Amount <= 0) throw new AppException("Tutar 0'dan büyük olmalıdır.");
        var siteId = Scope.SiteId(null, _user);
        if (!await _db.IncomeCategories.AnyAsync(c => c.IncomeCategoryId == r.IncomeCategoryId && c.SiteId == siteId, ct))
            throw AppException.NotFound("Gelir kategorisi bulunamadı.");

        if (r.PaymentMethod == PaymentMethod.Cash && r.CashAccountId is null)
            r = r with { CashAccountId = await DefaultCashId(siteId, ct) };
        if (r.PaymentMethod != PaymentMethod.Cash && r.BankAccountId is null)
            r = r with { BankAccountId = await DefaultBankId(siteId, ct) };

        var income = new Income
        {
            SiteId = siteId, IncomeCategoryId = r.IncomeCategoryId, IncomeDate = r.IncomeDate ?? DateTime.UtcNow,
            Amount = r.Amount, PaymentMethod = r.PaymentMethod, Description = r.Description, ReceiptNo = r.ReceiptNo,
            VillaId = r.VillaId, CashAccountId = r.CashAccountId, BankAccountId = r.BankAccountId,
            CreatedUserId = _user.UserId
        };
        _db.Incomes.Add(income);
        await _db.SaveChangesAsync(ct);

        var category = await _db.IncomeCategories.Where(c => c.IncomeCategoryId == r.IncomeCategoryId).Select(c => c.Name).FirstAsync(ct);
        var villaNo = r.VillaId is null ? null : await _db.Villas.Where(v => v.VillaId == r.VillaId).Select(v => v.VillaNo).FirstOrDefaultAsync(ct);
        return new IncomeListItemDto(income.IncomeId, category, income.IncomeDate, income.Amount, income.PaymentMethod,
            income.Description, income.ReceiptNo, villaNo);
    }

    public async Task<ExpenseListItemDto> CreateExpenseAsync(CreateExpenseRequest r, CancellationToken ct = default)
    {
        if (r.Amount <= 0) throw new AppException("Tutar 0'dan büyük olmalıdır.");
        var siteId = Scope.SiteId(null, _user);
        if (!await _db.ExpenseCategories.AnyAsync(c => c.ExpenseCategoryId == r.ExpenseCategoryId && c.SiteId == siteId, ct))
            throw AppException.NotFound("Gider kategorisi bulunamadı.");

        if (r.PaymentMethod == PaymentMethod.Cash && r.CashAccountId is null)
            r = r with { CashAccountId = await DefaultCashId(siteId, ct) };
        if (r.PaymentMethod != PaymentMethod.Cash && r.BankAccountId is null)
            r = r with { BankAccountId = await DefaultBankId(siteId, ct) };

        var expense = new Expense
        {
            SiteId = siteId, ExpenseCategoryId = r.ExpenseCategoryId, ExpenseDate = r.ExpenseDate ?? DateTime.UtcNow,
            Amount = r.Amount, PaymentMethod = r.PaymentMethod, Vendor = r.Vendor, InvoiceNo = r.InvoiceNo,
            Description = r.Description, CashAccountId = r.CashAccountId, BankAccountId = r.BankAccountId,
            CreatedUserId = _user.UserId
        };
        _db.Expenses.Add(expense);
        await _db.SaveChangesAsync(ct);

        var category = await _db.ExpenseCategories.Where(c => c.ExpenseCategoryId == r.ExpenseCategoryId).Select(c => c.Name).FirstAsync(ct);
        return new ExpenseListItemDto(expense.ExpenseId, category, expense.ExpenseDate, expense.Amount, expense.PaymentMethod,
            expense.Vendor, expense.InvoiceNo, expense.Description);
    }

    public async Task DeleteIncomeAsync(long id, CancellationToken ct = default)
    {
        var income = await _db.Incomes.FirstOrDefaultAsync(i => i.IncomeId == id, ct) ?? throw AppException.NotFound("Gelir kaydı bulunamadı.");
        EnsureSite(income.SiteId);
        income.IsDeleted = true;
        income.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteExpenseAsync(long id, CancellationToken ct = default)
    {
        var expense = await _db.Expenses.FirstOrDefaultAsync(e => e.ExpenseId == id, ct) ?? throw AppException.NotFound("Gider kaydı bulunamadı.");
        EnsureSite(expense.SiteId);
        expense.IsDeleted = true;
        expense.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task CreateTransferAsync(CreateTransferRequest r, CancellationToken ct = default)
    {
        if (r.Amount <= 0) throw new AppException("Virman tutarı 0'dan büyük olmalıdır.");
        var siteId = Scope.SiteId(null, _user);
        if (r.FromType == r.ToType && r.FromAccountId == r.ToAccountId)
            throw new AppException("Aynı hesap arasında virman yapılamaz.");

        _db.Transfers.Add(new Transfer
        {
            SiteId = siteId, FromType = r.FromType, FromAccountId = r.FromAccountId, ToType = r.ToType,
            ToAccountId = r.ToAccountId, Amount = r.Amount, TransferDate = r.TransferDate ?? DateTime.UtcNow,
            Description = r.Description, CreatedUserId = _user.UserId
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IncomeCategory> CreateIncomeCategoryAsync(string name, string code, long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var entity = new IncomeCategory { SiteId = resolved, Name = name, Code = code, CreatedUserId = _user.UserId };
        _db.IncomeCategories.Add(entity);
        await _db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task<ExpenseCategory> CreateExpenseCategoryAsync(string name, string code, long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var entity = new ExpenseCategory { SiteId = resolved, Name = name, Code = code, CreatedUserId = _user.UserId };
        _db.ExpenseCategories.Add(entity);
        await _db.SaveChangesAsync(ct);
        return entity;
    }

    private async Task<long?> DefaultCashId(long siteId, CancellationToken ct)
        => await _db.CashAccounts.Where(a => a.SiteId == siteId && a.IsActive).OrderBy(a => a.CashAccountId)
            .Select(a => (long?)a.CashAccountId).FirstOrDefaultAsync(ct);

    private async Task<long?> DefaultBankId(long siteId, CancellationToken ct)
        => await _db.BankAccounts.Where(a => a.SiteId == siteId && a.IsActive).OrderBy(a => a.BankAccountId)
            .Select(a => (long?)a.BankAccountId).FirstOrDefaultAsync(ct);

    private void EnsureSite(long siteId)
    {
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && _user.SiteId != siteId)
            throw AppException.Forbidden("Bu siteye erişim yetkiniz yok.");
    }
}
