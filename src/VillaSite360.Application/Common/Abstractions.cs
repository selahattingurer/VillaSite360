using Microsoft.EntityFrameworkCore;
using VillaSite360.Domain.Common;
using VillaSite360.Domain.Entities;

namespace VillaSite360.Application.Common;

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public class PageRequest
{
    private int _page = 1;
    private int _pageSize = 20;

    public int Page { get => _page; set => _page = value < 1 ? 1 : value; }
    public int PageSize { get => _pageSize; set => _pageSize = value is < 1 or > 200 ? 20 : value; }
    public string? SortBy { get; set; }
    public string? SortDirection { get; set; } = "asc";
    public int Skip => (Page - 1) * PageSize;
}

/// <summary>HTTP durum kodu taşıyan iş kuralı istisnası.</summary>
public class AppException : Exception
{
    public int StatusCode { get; }
    public Dictionary<string, string[]>? Errors { get; }

    public AppException(string message, int statusCode = 400, Dictionary<string, string[]>? errors = null) : base(message)
    {
        StatusCode = statusCode;
        Errors = errors;
    }

    public static AppException NotFound(string message = "Kayıt bulunamadı.") => new(message, 404);
    public static AppException Forbidden(string message = "Bu işlem için yetkiniz yok.") => new(message, 403);
    public static AppException Conflict(string message = "İş kuralı ihlali.") => new(message, 409);
}

/// <summary>API katmanında HttpContext üzerinden doldurulan oturum bilgisi.</summary>
public interface ICurrentUser
{
    long? UserId { get; }
    string? Email { get; }
    long? SiteId { get; }
    long? VillaId { get; }
    string? FullName { get; }
    IReadOnlySet<string> Permissions { get; }
    IReadOnlyList<string> Roles { get; }
    bool IsSuperAdmin { get; }
    bool HasPermission(string permission);
}

public static class Scope
{
    public static long SiteId(long? requested, ICurrentUser user)
    {
        if (user.IsSuperAdmin && requested.HasValue && requested.Value > 0)
            return requested.Value;
        if (user.SiteId is > 0) return user.SiteId.Value;
        if (requested is > 0) return requested.Value;
        throw new AppException("Site kapsamı belirlenemedi.", 403);
    }

    public static IQueryable<T> ForSite<T>(this IQueryable<T> query, long siteId) where T : ISiteScoped
        => query.Where(x => x.SiteId == siteId);

    /// <summary>Portal kullanıcısı ise sadece kendi villasına kısıtlar.</summary>
    public static IQueryable<T> ForPortalVilla<T>(this IQueryable<T> query, long? userVillaId) where T : class
    {
        if (userVillaId is null or 0) return query;
        return typeof(T) switch
        {
            _ when typeof(T) == typeof(Villa) => query.Where(v => ((Villa)(object)v).VillaId == userVillaId),
            _ => query
        };
    }
}

public interface IApplicationDbContext
{
    DbSet<Site> Sites { get; }
    DbSet<Block> Blocks { get; }
    DbSet<Villa> Villas { get; }
    DbSet<Owner> Owners { get; }
    DbSet<VillaOwner> VillaOwners { get; }
    DbSet<Tenant> Tenants { get; }
    DbSet<VillaTenant> VillaTenants { get; }
    DbSet<Vehicle> Vehicles { get; }
    DbSet<EmergencyContact> EmergencyContacts { get; }
    DbSet<SitePlan> SitePlans { get; }
    DbSet<SiteBranding> SiteBrandings { get; }
    DbSet<SitePlanRow> SitePlanRows { get; }
    DbSet<SitePlanUnit> SitePlanUnits { get; }
    DbSet<SitePlanObject> SitePlanObjects { get; }
    DbSet<Account> Accounts { get; }
    DbSet<AccountTransaction> AccountTransactions { get; }
    DbSet<TransactionType> TransactionTypes { get; }
    DbSet<DueDefinition> DueDefinitions { get; }
    DbSet<Due> Dues { get; }
    DbSet<InterestParameter> InterestParameters { get; }
    DbSet<Collection> Collections { get; }
    DbSet<CollectionAllocation> CollectionAllocations { get; }
    DbSet<IncomeCategory> IncomeCategories { get; }
    DbSet<ExpenseCategory> ExpenseCategories { get; }
    DbSet<CashAccount> CashAccounts { get; }
    DbSet<BankAccount> BankAccounts { get; }
    DbSet<Income> Incomes { get; }
    DbSet<Expense> Expenses { get; }
    DbSet<Transfer> Transfers { get; }
    DbSet<Voucher> Vouchers { get; }
    DbSet<VoucherLine> VoucherLines { get; }
    DbSet<Budget> Budgets { get; }
    DbSet<Department> Departments { get; }
    DbSet<Position> Positions { get; }
    DbSet<Employee> Employees { get; }
    DbSet<LeaveType> LeaveTypes { get; }
    DbSet<LeaveRequest> LeaveRequests { get; }
    DbSet<AdvanceRequest> AdvanceRequests { get; }
    DbSet<AssetCategory> AssetCategories { get; }
    DbSet<Asset> Assets { get; }
    DbSet<MaintenancePlan> MaintenancePlans { get; }
    DbSet<MaintenanceRecord> MaintenanceRecords { get; }
    DbSet<TicketCategory> TicketCategories { get; }
    DbSet<Ticket> Tickets { get; }
    DbSet<TicketHistory> TicketHistories { get; }
    DbSet<Announcement> Announcements { get; }
    DbSet<AnnouncementRead> AnnouncementReads { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<NotificationTemplate> NotificationTemplates { get; }
    DbSet<DocumentFolder> DocumentFolders { get; }
    DbSet<Document> Documents { get; }
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<Permission> Permissions { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<UserSite> UserSites { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<LoginLog> LoginLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default);
}

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) CreateAccessToken(User user, IEnumerable<string> roles, IEnumerable<string> permissions);
    string CreateRefreshToken();
    string HashRefreshToken(string token);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public static class QueryableExtensions
{
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(this IQueryable<T> query, PageRequest page, CancellationToken ct = default)
    {
        var total = await query.CountAsync(ct);
        var items = await query.Skip(page.Skip).Take(page.PageSize).ToListAsync(ct);
        return new PagedResult<T> { Items = items, Page = page.Page, PageSize = page.PageSize, TotalCount = total };
    }
}
