using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Application.Features.Dashboard;

public record MonthlyPointDto(string Period, decimal Income, decimal Expense, decimal Collection);
public record CategoryAmountDto(string Name, decimal Amount);
public record DashboardKpiDto(int TotalVillas, int OccupiedVillas, int TotalOwners, int TotalTenants,
    int OpenTickets, int OverdueDues, decimal TotalReceivable, decimal CollectedThisMonth,
    decimal CollectedThisYear, decimal CollectionRate, decimal CashBalance, decimal BankBalance,
    decimal MonthIncome, decimal MonthExpense, int UpcomingMaintenanceCount);
public record RecentCollectionDto(long CollectionId, string ReceiptNo, string VillaNo, decimal Amount, DateTime Date, string Status);
public record RecentTicketDto(long TicketId, string TicketNo, string Title, string Status, string Priority, DateTime OpenDate, string? VillaNo);
public record TopDebtorDto(long VillaId, string VillaNo, string? BlockName, string? OwnerName, decimal Balance, int OverdueCount);
public record DashboardSummaryDto(DashboardKpiDto Kpi, IReadOnlyList<MonthlyPointDto> Monthly,
    IReadOnlyList<CategoryAmountDto> ExpenseBreakdown, IReadOnlyList<RecentCollectionDto> RecentCollections,
    IReadOnlyList<RecentTicketDto> RecentTickets, IReadOnlyList<TopDebtorDto> TopDebtors);

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(long? siteId, CancellationToken ct = default);
}

public class DashboardService : IDashboardService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public DashboardService(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }

    public async Task<DashboardSummaryDto> GetSummaryAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var today = DateTime.UtcNow.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var yearStart = new DateTime(today.Year, 1, 1);

        var totalVillas = await _db.Villas.CountAsync(v => v.SiteId == resolved && !v.IsDeleted, ct);
        var occupiedVillas = await _db.Villas.CountAsync(v => v.SiteId == resolved && !v.IsDeleted && v.IsOccupied, ct);
        var totalOwners = await _db.Owners.CountAsync(o => o.SiteId == resolved && !o.IsDeleted, ct);
        var totalTenants = await _db.Tenants.CountAsync(t => t.SiteId == resolved && !t.IsDeleted, ct);
        var openTickets = await _db.Tickets.CountAsync(t => t.SiteId == resolved &&
            (t.Status == TicketStatus.Open || t.Status == TicketStatus.Assigned || t.Status == TicketStatus.InProgress), ct);
        var overdueDues = await _db.Dues.CountAsync(d => d.SiteId == resolved &&
            (d.Status == DueStatus.Open || d.Status == DueStatus.PartiallyPaid) && d.DueDate < today, ct);
        var upcomingMaintenance = await _db.MaintenancePlans.CountAsync(m => m.SiteId == resolved && m.IsActive &&
            m.NextMaintenanceDate <= today.AddDays(30), ct);

        var totalDueAmount = (decimal)await _db.Dues.Where(d => d.SiteId == resolved && d.Status != DueStatus.Cancelled)
            .SumAsync(d => (double)(d.Amount + d.InterestAmount), ct);
        var totalPaid = (decimal)await _db.Dues.Where(d => d.SiteId == resolved && d.Status != DueStatus.Cancelled)
            .SumAsync(d => (double)d.PaidAmount, ct);
        var totalReceivable = (decimal)await _db.AccountTransactions
            .Where(t => t.SiteId == resolved)
            .SumAsync(t => (double)(t.DebitAmount - t.CreditAmount), ct)
            + (decimal)await _db.Accounts.Where(a => a.SiteId == resolved).SumAsync(a => (double)a.OpeningBalance, ct);

        var collectedThisMonth = (decimal)await _db.Collections
            .Where(c => c.SiteId == resolved && c.Status == CollectionStatus.Active && c.CollectionDate >= monthStart)
            .SumAsync(c => (double)c.Amount, ct);
        var collectedThisYear = (decimal)await _db.Collections
            .Where(c => c.SiteId == resolved && c.Status == CollectionStatus.Active && c.CollectionDate >= yearStart)
            .SumAsync(c => (double)c.Amount, ct);
        var monthOtherIncome = (decimal)await _db.Incomes.Where(i => i.SiteId == resolved && i.IncomeDate >= monthStart)
            .SumAsync(i => (double)i.Amount, ct);
        var monthIncome = monthOtherIncome + collectedThisMonth;
        var monthExpense = (decimal)await _db.Expenses.Where(e => e.SiteId == resolved && e.ExpenseDate >= monthStart)
            .SumAsync(e => (double)e.Amount, ct);
        var collectionRate = totalDueAmount <= 0 ? 0 : Math.Round(totalPaid / totalDueAmount * 100, 1);

        var cash = (decimal)await _db.CashAccounts.Where(a => a.SiteId == resolved).SumAsync(a => (double)a.OpeningBalance, ct)
                   + (decimal)await _db.Incomes.Where(i => i.SiteId == resolved && i.CashAccountId != null).SumAsync(i => (double)i.Amount, ct)
                   + (decimal)await _db.Collections.Where(c => c.SiteId == resolved && c.Status == CollectionStatus.Active && c.CashAccountId != null).SumAsync(c => (double)c.Amount, ct)
                   - (decimal)await _db.Expenses.Where(e => e.SiteId == resolved && e.CashAccountId != null).SumAsync(e => (double)e.Amount, ct);

        var bank = (decimal)await _db.BankAccounts.Where(a => a.SiteId == resolved).SumAsync(a => (double)a.OpeningBalance, ct)
                   + (decimal)await _db.Incomes.Where(i => i.SiteId == resolved && i.BankAccountId != null).SumAsync(i => (double)i.Amount, ct)
                   + (decimal)await _db.Collections.Where(c => c.SiteId == resolved && c.Status == CollectionStatus.Active && c.BankAccountId != null).SumAsync(c => (double)c.Amount, ct)
                   - (decimal)await _db.Expenses.Where(e => e.SiteId == resolved && e.BankAccountId != null).SumAsync(e => (double)e.Amount, ct);

        var kpi = new DashboardKpiDto(totalVillas, occupiedVillas, totalOwners, totalTenants, openTickets, overdueDues,
            totalReceivable, collectedThisMonth, collectedThisYear, collectionRate, cash, bank, monthIncome, monthExpense, upcomingMaintenance);

        var monthly = new List<MonthlyPointDto>();
        for (var i = 5; i >= 0; i--)
        {
            var start = monthStart.AddMonths(-i);
            var end = start.AddMonths(1);
            var inc = (decimal)await _db.Incomes.Where(x => x.SiteId == resolved && x.IncomeDate >= start && x.IncomeDate < end)
                .SumAsync(x => (double)x.Amount, ct);
            var exp = (decimal)await _db.Expenses.Where(x => x.SiteId == resolved && x.ExpenseDate >= start && x.ExpenseDate < end)
                .SumAsync(x => (double)x.Amount, ct);
            var col = (decimal)await _db.Collections.Where(x => x.SiteId == resolved && x.Status == CollectionStatus.Active &&
                    x.CollectionDate >= start && x.CollectionDate < end).SumAsync(x => (double)x.Amount, ct);
            monthly.Add(new MonthlyPointDto(start.ToString("yyyy-MM"), inc, exp, col));
        }

        var expenseBreakdown = (await _db.Expenses.AsNoTracking()
                .Where(e => e.SiteId == resolved && e.ExpenseDate >= yearStart)
                .Select(e => new { Category = e.Category!.Name, e.Amount }).ToListAsync(ct))
            .GroupBy(e => e.Category)
            .Select(g => new CategoryAmountDto(g.Key, g.Sum(x => x.Amount)))
            .OrderByDescending(x => x.Amount).ToList();

        var recentCollections = await _db.Collections.AsNoTracking().Where(c => c.SiteId == resolved)
            .OrderByDescending(c => c.CollectionDate).Take(6)
            .Select(c => new RecentCollectionDto(c.CollectionId, c.ReceiptNo, c.Villa!.VillaNo, c.Amount, c.CollectionDate,
                c.Status == CollectionStatus.Active ? "Aktif" : "İptal")).ToListAsync(ct);

        var recentTickets = await _db.Tickets.AsNoTracking().Where(t => t.SiteId == resolved)
            .OrderByDescending(t => t.OpenDate).Take(6)
            .Select(t => new RecentTicketDto(t.TicketId, t.TicketNo, t.Title, t.Status.ToString(), t.Priority.ToString(),
                t.OpenDate, t.Villa!.VillaNo)).ToListAsync(ct);

        var siteAccounts = await _db.Accounts.AsNoTracking().Where(a => a.SiteId == resolved && a.VillaId != null)
            .Select(a => new { a.AccountId, VillaId = a.VillaId!.Value, a.OpeningBalance }).ToListAsync(ct);
        var siteTransactions = await _db.AccountTransactions.AsNoTracking().Where(t => t.SiteId == resolved)
            .Select(t => new { t.AccountId, t.DebitAmount, t.CreditAmount }).ToListAsync(ct);
        var villaBalances = siteAccounts.GroupBy(a => a.VillaId).ToDictionary(
            g => g.Key,
            g => g.Sum(a => a.OpeningBalance) + siteTransactions.Where(t => g.Any(a => a.AccountId == t.AccountId))
                .Sum(t => t.DebitAmount - t.CreditAmount));

        var topDebtors = villaBalances.Where(b => b.Value > 0)
            .OrderByDescending(b => b.Value).Take(5)
            .Select(b => new { VillaId = b.Key, Net = b.Value }).ToList();

        var debtorVillaIds = topDebtors.Select(d => d.VillaId).ToList();
        var villaInfos = await _db.Villas.AsNoTracking().Where(v => debtorVillaIds.Contains(v.VillaId))
            .Select(v => new { v.VillaId, v.VillaNo, BlockName = v.Block!.Name,
                OwnerName = v.Owners.Where(o => o.IsActive).Select(o => o.Owner!.FullName).FirstOrDefault() }).ToListAsync(ct);
        var overdueCounts = await _db.Dues.AsNoTracking().Where(d => debtorVillaIds.Contains(d.VillaId) &&
                (d.Status == DueStatus.Open || d.Status == DueStatus.PartiallyPaid) && d.DueDate < today)
            .GroupBy(d => d.VillaId).Select(g => new { VillaId = g.Key, Count = g.Count() }).ToListAsync(ct);

        var topDebtorDtos = topDebtors.Select(d =>
        {
            var info = villaInfos.FirstOrDefault(v => v.VillaId == d.VillaId);
            return new TopDebtorDto(d.VillaId, info?.VillaNo ?? "", info?.BlockName, info?.OwnerName, d.Net,
                overdueCounts.FirstOrDefault(o => o.VillaId == d.VillaId)?.Count ?? 0);
        }).ToList();

        return new DashboardSummaryDto(kpi, monthly, expenseBreakdown, recentCollections, recentTickets, topDebtorDtos);
    }
}
