using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Application.Features.Reports;

public class DebtorFilter : PageRequest
{
    public long? SiteId { get; set; }
    public string? Search { get; set; }
    public bool OnlyOverdue { get; set; }
}

public record DebtorDto(long VillaId, string VillaNo, string? BlockName, string? OwnerName, string? Phone,
    decimal Balance, decimal OverdueAmount, int OverdueCount, DateTime? OldestDueDate, DateTime? LastPaymentDate);
public record CollectionReportDto(DateTime StartDate, DateTime EndDate, int Count, decimal Total, decimal CancelledTotal,
    IReadOnlyList<PaymentMethodTotalDto> ByMethod, IReadOnlyList<MonthlyCollectionDto> ByMonth, IReadOnlyList<BlockCollectionDto> ByBlock);
public record PaymentMethodTotalDto(string Method, int Count, decimal Total);
public record MonthlyCollectionDto(string Period, int Count, decimal Total);
public record BlockCollectionDto(string BlockName, int VillaCount, decimal Collected, decimal Outstanding);
public record IncomeExpenseRowDto(string Period, decimal Income, decimal Expense, decimal Net);
public record CategoryTotalDto(string Category, decimal Amount);
public record IncomeExpenseReportDto(DateTime StartDate, DateTime EndDate, decimal TotalIncome, decimal TotalExpense,
    decimal Net, IReadOnlyList<IncomeExpenseRowDto> Monthly, IReadOnlyList<CategoryTotalDto> IncomeByCategory,
    IReadOnlyList<CategoryTotalDto> ExpenseByCategory);
public record BudgetComparisonDto(int Year, decimal TotalPlanned, decimal TotalActual,
    IReadOnlyList<BudgetComparisonLineDto> Lines);
public record BudgetComparisonLineDto(string Category, decimal Planned, decimal Actual, decimal Variance);

public interface IReportService
{
    Task<PagedResult<DebtorDto>> GetDebtorsAsync(DebtorFilter filter, CancellationToken ct = default);
    Task<CollectionReportDto> GetCollectionsReportAsync(DateTime? start, DateTime? end, long? siteId, CancellationToken ct = default);
    Task<IncomeExpenseReportDto> GetIncomeExpenseReportAsync(DateTime? start, DateTime? end, long? siteId, CancellationToken ct = default);
    Task<BudgetComparisonDto> GetBudgetComparisonAsync(int? year, long? siteId, CancellationToken ct = default);
}

public class ReportService : IReportService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public ReportService(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }

    public async Task<PagedResult<DebtorDto>> GetDebtorsAsync(DebtorFilter f, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(f.SiteId, _user);
        var today = DateTime.UtcNow.Date;

        var siteAccounts = await _db.Accounts.AsNoTracking().Where(a => a.SiteId == siteId && a.VillaId != null)
            .Select(a => new { a.AccountId, VillaId = a.VillaId!.Value, a.OpeningBalance }).ToListAsync(ct);
        var siteTransactions = await _db.AccountTransactions.AsNoTracking().Where(t => t.SiteId == siteId)
            .Select(t => new { t.AccountId, t.DebitAmount, t.CreditAmount }).ToListAsync(ct);
        var accountMap = siteAccounts.ToDictionary(a => a.AccountId, a => a.VillaId);

        var balanceMap = new Dictionary<long, decimal>();
        foreach (var a in siteAccounts)
            balanceMap[a.VillaId] = balanceMap.GetValueOrDefault(a.VillaId) + a.OpeningBalance;
        foreach (var t in siteTransactions)
        {
            if (!accountMap.TryGetValue(t.AccountId, out var vid)) continue;
            balanceMap[vid] = balanceMap.GetValueOrDefault(vid) + t.DebitAmount - t.CreditAmount;
        }

        var debtorIds = balanceMap.Where(x => x.Value > 0.5m).Select(x => x.Key).ToList();
        if (debtorIds.Count == 0)
            return new PagedResult<DebtorDto> { Items = Array.Empty<DebtorDto>(), Page = f.Page, PageSize = f.PageSize, TotalCount = 0 };

        var villas = await _db.Villas.AsNoTracking().Where(v => debtorIds.Contains(v.VillaId))
            .Select(v => new
            {
                v.VillaId, v.VillaNo, BlockName = v.Block!.Name,
                Owner = v.Owners.Where(o => o.IsActive).Select(o => new { o.Owner!.FullName, o.Owner.Phone }).FirstOrDefault()
            }).ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim().ToLower();
            villas = villas.Where(v => v.VillaNo.ToLower().Contains(s)
                || (v.Owner != null && (v.Owner.FullName.ToLower().Contains(s) || (v.Owner.Phone ?? "").Contains(s)))).ToList();
        }

        var overdue = await _db.Dues.AsNoTracking().Where(d => debtorIds.Contains(d.VillaId) &&
                (d.Status == DueStatus.Open || d.Status == DueStatus.PartiallyPaid))
            .Select(d => new { d.VillaId, d.DueDate, Remaining = d.Amount + d.InterestAmount - d.PaidAmount })
            .ToListAsync(ct);
        var lastPayments = await _db.Collections.AsNoTracking().Where(c => debtorIds.Contains(c.VillaId) && c.Status == CollectionStatus.Active)
            .GroupBy(c => c.VillaId)
            .Select(g => new { VillaId = g.Key, Last = g.Max(x => x.CollectionDate) }).ToListAsync(ct);

        var rows = villas.Select(v =>
        {
            var villaOverdue = overdue.Where(o => o.VillaId == v.VillaId && o.DueDate < today).ToList();
            return new DebtorDto(v.VillaId, v.VillaNo, v.BlockName, v.Owner?.FullName, v.Owner?.Phone,
                balanceMap.GetValueOrDefault(v.VillaId), villaOverdue.Sum(o => o.Remaining), villaOverdue.Count,
                villaOverdue.OrderBy(o => o.DueDate).Select(o => (DateTime?)o.DueDate).FirstOrDefault(),
                lastPayments.FirstOrDefault(l => l.VillaId == v.VillaId)?.Last);
        }).Where(x => !f.OnlyOverdue || x.OverdueCount > 0)
          .OrderByDescending(x => x.Balance).ToList();

        return new PagedResult<DebtorDto>
        {
            Items = rows.Skip(f.Skip).Take(f.PageSize).ToList(),
            Page = f.Page, PageSize = f.PageSize, TotalCount = rows.Count
        };
    }

    public async Task<CollectionReportDto> GetCollectionsReportAsync(DateTime? start, DateTime? end, long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var startDate = (start ?? new DateTime(DateTime.UtcNow.Year, 1, 1)).Date;
        var endDate = (end ?? DateTime.UtcNow).Date.AddDays(1).AddSeconds(-1);

        var q = _db.Collections.AsNoTracking().Where(c => c.SiteId == resolved && c.CollectionDate >= startDate && c.CollectionDate <= endDate);
        var all = await q.Select(c => new { c.CollectionId, c.Amount, c.PaymentMethod, c.Status, c.CollectionDate, c.VillaId, BlockName = c.Villa!.Block!.Name })
            .ToListAsync(ct);
        var active = all.Where(x => x.Status == CollectionStatus.Active).ToList();

        var byMethod = active.GroupBy(x => x.PaymentMethod)
            .Select(g => new PaymentMethodTotalDto(MethodName(g.Key), g.Count(), g.Sum(x => x.Amount)))
            .OrderByDescending(x => x.Total).ToList();

        var byMonth = active.GroupBy(x => x.CollectionDate.ToString("yyyy-MM"))
            .Select(g => new MonthlyCollectionDto(g.Key, g.Count(), g.Sum(x => x.Amount)))
            .OrderBy(x => x.Period).ToList();

        var blockStats = await _db.Blocks.AsNoTracking().Where(b => b.SiteId == resolved).ToListAsync(ct);
        var blockAccounts = await _db.Accounts.AsNoTracking()
            .Where(a => a.SiteId == resolved && a.VillaId != null && a.Villa!.BlockId != null)
            .Select(a => new { a.AccountId, BlockId = a.Villa!.BlockId!.Value, a.OpeningBalance }).ToListAsync(ct);
        var blockTransactions = await _db.AccountTransactions.AsNoTracking().Where(t => t.SiteId == resolved)
            .Select(t => new { t.AccountId, t.DebitAmount, t.CreditAmount }).ToListAsync(ct);
        var blockAccountMap = blockAccounts.ToDictionary(a => a.AccountId, a => a.BlockId);
        var blockBalanceMap = new Dictionary<long, decimal>();
        foreach (var a in blockAccounts)
            blockBalanceMap[a.BlockId] = blockBalanceMap.GetValueOrDefault(a.BlockId) + a.OpeningBalance;
        foreach (var t in blockTransactions)
        {
            if (!blockAccountMap.TryGetValue(t.AccountId, out var bid)) continue;
            blockBalanceMap[bid] = blockBalanceMap.GetValueOrDefault(bid) + t.DebitAmount - t.CreditAmount;
        }

        var byBlock = blockStats.Select(b => new BlockCollectionDto(b.Name,
            active.Where(x => x.BlockName == b.Name).Count(),
            active.Where(x => x.BlockName == b.Name).Sum(x => x.Amount),
            blockBalanceMap.GetValueOrDefault(b.BlockId))).ToList();

        return new CollectionReportDto(startDate, endDate, active.Count, active.Sum(x => x.Amount),
            all.Where(x => x.Status == CollectionStatus.Cancelled).Sum(x => x.Amount), byMethod, byMonth, byBlock);
    }

    public async Task<IncomeExpenseReportDto> GetIncomeExpenseReportAsync(DateTime? start, DateTime? end, long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var startDate = (start ?? new DateTime(DateTime.UtcNow.Year, 1, 1)).Date;
        var endDate = (end ?? DateTime.UtcNow).Date.AddDays(1).AddSeconds(-1);

        var incomes = await _db.Incomes.AsNoTracking().Where(i => i.SiteId == resolved && i.IncomeDate >= startDate && i.IncomeDate <= endDate)
            .Select(i => new { i.Amount, i.IncomeDate, Category = i.Category!.Name }).ToListAsync(ct);
        var collections = await _db.Collections.AsNoTracking()
            .Where(c => c.SiteId == resolved && c.Status == CollectionStatus.Active && c.CollectionDate >= startDate && c.CollectionDate <= endDate)
            .Select(c => new { c.Amount, c.CollectionDate }).ToListAsync(ct);
        // Aidat tahsilatları da gelir tarafında raporlanır.
        var allIncomes = incomes.Select(i => new Inflow(i.Amount, i.IncomeDate, i.Category))
            .Concat(collections.Select(c => new Inflow(c.Amount, c.CollectionDate, "Aidat Tahsilatı"))).ToList();
        var expenses = await _db.Expenses.AsNoTracking().Where(e => e.SiteId == resolved && e.ExpenseDate >= startDate && e.ExpenseDate <= endDate)
            .Select(e => new { e.Amount, e.ExpenseDate, Category = e.Category!.Name }).ToListAsync(ct);

        var months = new List<IncomeExpenseRowDto>();
        var cursor = new DateTime(startDate.Year, startDate.Month, 1);
        while (cursor <= endDate)
        {
            var next = cursor.AddMonths(1);
            months.Add(new IncomeExpenseRowDto(cursor.ToString("yyyy-MM"),
                allIncomes.Where(x => x.Date >= cursor && x.Date < next).Sum(x => x.Amount),
                expenses.Where(x => x.ExpenseDate >= cursor && x.ExpenseDate < next).Sum(x => x.Amount),
                0));
            cursor = next;
        }
        var monthly = months.Select(m => m with { Net = m.Income - m.Expense }).ToList();

        return new IncomeExpenseReportDto(startDate, endDate, allIncomes.Sum(x => x.Amount), expenses.Sum(x => x.Amount),
            allIncomes.Sum(x => x.Amount) - expenses.Sum(x => x.Amount), monthly,
            allIncomes.GroupBy(x => x.Category).Select(g => new CategoryTotalDto(g.Key, g.Sum(x => x.Amount))).OrderByDescending(x => x.Amount).ToList(),
            expenses.GroupBy(x => x.Category).Select(g => new CategoryTotalDto(g.Key, g.Sum(x => x.Amount))).OrderByDescending(x => x.Amount).ToList());
    }

    public async Task<BudgetComparisonDto> GetBudgetComparisonAsync(int? year, long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var y = year ?? DateTime.UtcNow.Year;
        var budgets = await _db.Budgets.AsNoTracking().Where(b => b.SiteId == resolved && b.Year == y).ToListAsync(ct);
        var start = new DateTime(y, 1, 1);
        var end = start.AddYears(1);
        var actuals = await _db.Expenses.AsNoTracking().Where(e => e.SiteId == resolved && e.ExpenseDate >= start && e.ExpenseDate < end)
            .GroupBy(e => e.Category!.Name).Select(g => new { Category = g.Key, Amount = (decimal)g.Sum(x => (double)x.Amount) }).ToListAsync(ct);

        var categories = budgets.Select(b => b.Category).Union(actuals.Select(a => a.Category)).Distinct();
        var lines = categories.Select(c =>
        {
            var planned = budgets.Where(b => b.Category == c).Sum(b => b.PlannedAmount);
            var actual = actuals.Where(a => a.Category == c).Sum(a => a.Amount);
            return new BudgetComparisonLineDto(c, planned, actual, planned - actual);
        }).OrderByDescending(x => x.Actual).ToList();

        return new BudgetComparisonDto(y, lines.Sum(x => x.Planned), lines.Sum(x => x.Actual), lines);
    }

    private sealed record Inflow(decimal Amount, DateTime Date, string Category);

    private static string MethodName(PaymentMethod m) => m switch
    {
        PaymentMethod.Cash => "Nakit",
        PaymentMethod.BankTransfer => "Havale/EFT",
        PaymentMethod.CreditCard => "Kredi Kartı",
        PaymentMethod.Online => "Online",
        _ => "Diğer"
    };
}
