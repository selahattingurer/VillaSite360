using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Entities;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Application.Features.Assets;

public class AssetFilter : PageRequest
{
    public long? SiteId { get; set; }
    public string? Search { get; set; }
    public long? CategoryId { get; set; }
    public AssetStatus? Status { get; set; }
}

public record AssetCategoryDto(long AssetCategoryId, string CategoryName, int AssetCount);
public record AssetListItemDto(long AssetId, string AssetCode, string AssetName, string CategoryName, string? Location,
    AssetStatus Status, decimal? PurchaseAmount, DateTime? WarrantyEndDate, string? AssignedEmployee, DateTime? NextMaintenance);
public record AssetDetailDto(long AssetId, string AssetCode, string AssetName, long AssetCategoryId, string CategoryName,
    string? Location, string? SerialNumber, DateTime? PurchaseDate, decimal? PurchaseAmount, DateTime? WarrantyEndDate,
    AssetStatus Status, long? AssignedEmployeeId, string? AssignedEmployeeName, string? Notes,
    IReadOnlyList<MaintenancePlanDto> Plans, IReadOnlyList<MaintenanceRecordDto> Records);
public record UpsertAssetRequest(string AssetCode, string AssetName, long AssetCategoryId, string? Location,
    string? SerialNumber, DateTime? PurchaseDate, decimal? PurchaseAmount, DateTime? WarrantyEndDate,
    AssetStatus Status, long? AssignedEmployeeId, string? Notes);
public record AssignAssetRequest(long? EmployeeId);

public record MaintenancePlanDto(long MaintenancePlanId, long AssetId, string AssetName, string Title, int PeriodicityDays,
    DateTime NextMaintenanceDate, DateTime? LastMaintenanceDate, decimal? EstimatedCost, string? Vendor, bool IsActive,
    bool IsDueSoon, bool IsOverdue, IReadOnlyList<MaintenanceRecordDto>? Records = null);
public record CreateMaintenancePlanRequest(long AssetId, string Title, int PeriodicityDays, DateTime? StartDate,
    decimal? EstimatedCost, string? Vendor, string? Notes);
public record MaintenanceRecordDto(long MaintenanceRecordId, long AssetId, string AssetName, string? PlanTitle,
    DateTime MaintenanceDate, string Description, decimal? Cost, string? Vendor, string? PerformedBy);
public record CreateMaintenanceRecordRequest(long AssetId, long? MaintenancePlanId, DateTime? MaintenanceDate,
    string Description, decimal? Cost, string? Vendor, string? PerformedBy);

public interface IAssetService
{
    Task<IReadOnlyList<AssetCategoryDto>> GetCategoriesAsync(long? siteId, CancellationToken ct = default);
    Task<PagedResult<AssetListItemDto>> GetAssetsAsync(AssetFilter filter, CancellationToken ct = default);
    Task<AssetDetailDto> GetAssetAsync(long id, CancellationToken ct = default);
    Task<AssetDetailDto> CreateAssetAsync(UpsertAssetRequest request, CancellationToken ct = default);
    Task<AssetDetailDto> UpdateAssetAsync(long id, UpsertAssetRequest request, CancellationToken ct = default);
    Task DeleteAssetAsync(long id, CancellationToken ct = default);
    Task AssignAssetAsync(long id, AssignAssetRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<MaintenancePlanDto>> GetMaintenancePlansAsync(bool? onlyDue, CancellationToken ct = default);
    Task<MaintenancePlanDto> CreateMaintenancePlanAsync(CreateMaintenancePlanRequest request, CancellationToken ct = default);
    Task<MaintenanceRecordDto> CreateMaintenanceRecordAsync(CreateMaintenanceRecordRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<MaintenanceRecordDto>> GetMaintenanceRecordsAsync(long? assetId, CancellationToken ct = default);
}

public class AssetService : IAssetService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public AssetService(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }

    public async Task<IReadOnlyList<AssetCategoryDto>> GetCategoriesAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var categories = await _db.AssetCategories.AsNoTracking().Where(c => c.SiteId == resolved).OrderBy(c => c.CategoryName)
            .Select(c => new { c.AssetCategoryId, c.CategoryName }).ToListAsync(ct);
        var counts = await _db.Assets.AsNoTracking().Where(a => a.SiteId == resolved && !a.IsDeleted)
            .GroupBy(a => a.AssetCategoryId).Select(g => new { CategoryId = g.Key, Count = g.Count() }).ToListAsync(ct);
        return categories.Select(c => new AssetCategoryDto(c.AssetCategoryId, c.CategoryName,
            counts.FirstOrDefault(x => x.CategoryId == c.AssetCategoryId)?.Count ?? 0)).ToList();
    }

    public async Task<PagedResult<AssetListItemDto>> GetAssetsAsync(AssetFilter f, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(f.SiteId, _user);
        var q = _db.Assets.AsNoTracking().Where(a => a.SiteId == siteId);
        if (f.CategoryId is > 0) q = q.Where(a => a.AssetCategoryId == f.CategoryId);
        if (f.Status.HasValue) q = q.Where(a => a.Status == f.Status);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim().ToLower();
            q = q.Where(a => a.AssetName.ToLower().Contains(s) || a.AssetCode.ToLower().Contains(s)
                || (a.SerialNumber ?? "").ToLower().Contains(s) || (a.Location ?? "").ToLower().Contains(s));
        }
        q = q.OrderBy(a => a.AssetName);
        var total = await q.CountAsync(ct);
        var items = await q.Skip(f.Skip).Take(f.PageSize).Select(a => new AssetListItemDto(
            a.AssetId, a.AssetCode, a.AssetName, a.Category!.CategoryName, a.Location, a.Status, a.PurchaseAmount,
            a.WarrantyEndDate, a.AssignedEmployee!.FirstName + " " + a.AssignedEmployee.LastName,
            a.MaintenancePlans.Where(p => p.IsActive).Min(p => (DateTime?)p.NextMaintenanceDate))).ToListAsync(ct);
        return new PagedResult<AssetListItemDto> { Items = items, Page = f.Page, PageSize = f.PageSize, TotalCount = total };
    }

    public async Task<AssetDetailDto> GetAssetAsync(long id, CancellationToken ct = default)
    {
        var a = await _db.Assets.AsNoTracking().Include(x => x.Category).Include(x => x.AssignedEmployee)
            .Include(x => x.MaintenancePlans).Include(x => x.MaintenanceRecords)
            .FirstOrDefaultAsync(x => x.AssetId == id, ct) ?? throw AppException.NotFound("Demirbaş bulunamadı.");
        EnsureSite(a.SiteId);
        var today = DateTime.UtcNow.Date;

        var plans = a.MaintenancePlans.OrderBy(p => p.NextMaintenanceDate).Select(p => new MaintenancePlanDto(
            p.MaintenancePlanId, p.AssetId, a.AssetName, p.Title, p.PeriodicityDays, p.NextMaintenanceDate,
            p.LastMaintenanceDate, p.EstimatedCost, p.Vendor, p.IsActive,
            p.NextMaintenanceDate <= today.AddDays(7) && p.NextMaintenanceDate >= today,
            p.NextMaintenanceDate < today)).ToList();

        var records = a.MaintenanceRecords.OrderByDescending(r => r.MaintenanceDate).Select(r => new MaintenanceRecordDto(
            r.MaintenanceRecordId, r.AssetId, a.AssetName, a.MaintenancePlans.FirstOrDefault(p => p.MaintenancePlanId == r.MaintenancePlanId)?.Title,
            r.MaintenanceDate, r.Description, r.Cost, r.Vendor, r.PerformedBy)).ToList();

        return new AssetDetailDto(a.AssetId, a.AssetCode, a.AssetName, a.AssetCategoryId, a.Category?.CategoryName ?? "",
            a.Location, a.SerialNumber, a.PurchaseDate, a.PurchaseAmount, a.WarrantyEndDate, a.Status,
            a.AssignedEmployeeId, a.AssignedEmployee?.FullName, a.Notes, plans, records);
    }

    public async Task<AssetDetailDto> CreateAssetAsync(UpsertAssetRequest r, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        if (string.IsNullOrWhiteSpace(r.AssetName)) throw new AppException("Demirbaş adı zorunludur.");
        if (await _db.Assets.AnyAsync(a => a.SiteId == siteId && a.AssetCode == r.AssetCode, ct))
            throw AppException.Conflict("Bu demirbaş kodu zaten kullanılıyor.");

        var entity = new Asset
        {
            SiteId = siteId, AssetCode = r.AssetCode.Trim(), AssetName = r.AssetName.Trim(), AssetCategoryId = r.AssetCategoryId,
            Location = r.Location, SerialNumber = r.SerialNumber, PurchaseDate = r.PurchaseDate, PurchaseAmount = r.PurchaseAmount,
            WarrantyEndDate = r.WarrantyEndDate, Status = r.Status, AssignedEmployeeId = r.AssignedEmployeeId,
            Notes = r.Notes, CreatedUserId = _user.UserId
        };
        _db.Assets.Add(entity);
        await _db.SaveChangesAsync(ct);
        return await GetAssetAsync(entity.AssetId, ct);
    }

    public async Task<AssetDetailDto> UpdateAssetAsync(long id, UpsertAssetRequest r, CancellationToken ct = default)
    {
        var a = await _db.Assets.FirstOrDefaultAsync(x => x.AssetId == id, ct) ?? throw AppException.NotFound("Demirbaş bulunamadı.");
        EnsureSite(a.SiteId);
        a.AssetCode = r.AssetCode.Trim();
        a.AssetName = r.AssetName.Trim();
        a.AssetCategoryId = r.AssetCategoryId;
        a.Location = r.Location;
        a.SerialNumber = r.SerialNumber;
        a.PurchaseDate = r.PurchaseDate;
        a.PurchaseAmount = r.PurchaseAmount;
        a.WarrantyEndDate = r.WarrantyEndDate;
        a.Status = r.Status;
        a.AssignedEmployeeId = r.AssignedEmployeeId;
        a.Notes = r.Notes;
        a.UpdatedDate = DateTime.UtcNow;
        a.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);
        return await GetAssetAsync(id, ct);
    }

    public async Task DeleteAssetAsync(long id, CancellationToken ct = default)
    {
        var a = await _db.Assets.FirstOrDefaultAsync(x => x.AssetId == id, ct) ?? throw AppException.NotFound("Demirbaş bulunamadı.");
        EnsureSite(a.SiteId);
        a.IsDeleted = true;
        a.Status = AssetStatus.Retired;
        await _db.SaveChangesAsync(ct);
    }

    public async Task AssignAssetAsync(long id, AssignAssetRequest r, CancellationToken ct = default)
    {
        var a = await _db.Assets.FirstOrDefaultAsync(x => x.AssetId == id, ct) ?? throw AppException.NotFound("Demirbaş bulunamadı.");
        EnsureSite(a.SiteId);
        a.AssignedEmployeeId = r.EmployeeId;
        a.UpdatedDate = DateTime.UtcNow;
        a.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<MaintenancePlanDto>> GetMaintenancePlansAsync(bool? onlyDue, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var today = DateTime.UtcNow.Date;
        var q = _db.MaintenancePlans.AsNoTracking().Where(p => p.SiteId == siteId && p.IsActive);
        if (onlyDue == true) q = q.Where(p => p.NextMaintenanceDate <= today.AddDays(30));
        return await q.OrderBy(p => p.NextMaintenanceDate).Take(300).Select(p => new MaintenancePlanDto(
            p.MaintenancePlanId, p.AssetId, p.Asset!.AssetName, p.Title, p.PeriodicityDays, p.NextMaintenanceDate,
            p.LastMaintenanceDate, p.EstimatedCost, p.Vendor, p.IsActive,
            p.NextMaintenanceDate <= today.AddDays(7) && p.NextMaintenanceDate >= today,
            p.NextMaintenanceDate < today)).ToListAsync(ct);
    }

    public async Task<MaintenancePlanDto> CreateMaintenancePlanAsync(CreateMaintenancePlanRequest r, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var asset = await _db.Assets.AsNoTracking().FirstOrDefaultAsync(a => a.AssetId == r.AssetId && a.SiteId == siteId, ct)
                    ?? throw AppException.NotFound("Demirbaş bulunamadı.");
        if (r.PeriodicityDays <= 0) throw new AppException("Periyot gün sayısı 0'dan büyük olmalıdır.");

        var start = r.StartDate ?? DateTime.UtcNow.Date;
        var plan = new MaintenancePlan
        {
            SiteId = siteId, AssetId = r.AssetId, Title = r.Title, PeriodicityDays = r.PeriodicityDays,
            StartDate = start, NextMaintenanceDate = start, EstimatedCost = r.EstimatedCost, Vendor = r.Vendor,
            Notes = r.Notes, IsActive = true, CreatedUserId = _user.UserId
        };
        _db.MaintenancePlans.Add(plan);
        await _db.SaveChangesAsync(ct);

        var today = DateTime.UtcNow.Date;
        return new MaintenancePlanDto(plan.MaintenancePlanId, plan.AssetId, asset.AssetName, plan.Title, plan.PeriodicityDays,
            plan.NextMaintenanceDate, plan.LastMaintenanceDate, plan.EstimatedCost, plan.Vendor, plan.IsActive,
            plan.NextMaintenanceDate <= today.AddDays(7), plan.NextMaintenanceDate < today);
    }

    public async Task<MaintenanceRecordDto> CreateMaintenanceRecordAsync(CreateMaintenanceRecordRequest r, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var asset = await _db.Assets.AsNoTracking().FirstOrDefaultAsync(a => a.AssetId == r.AssetId && a.SiteId == siteId, ct)
                    ?? throw AppException.NotFound("Demirbaş bulunamadı.");
        var date = (r.MaintenanceDate ?? DateTime.UtcNow).Date;

        var record = new MaintenanceRecord
        {
            SiteId = siteId, AssetId = r.AssetId, MaintenancePlanId = r.MaintenancePlanId, MaintenanceDate = date,
            Description = r.Description, Cost = r.Cost, Vendor = r.Vendor, PerformedBy = r.PerformedBy,
            CreatedUserId = _user.UserId
        };
        _db.MaintenanceRecords.Add(record);

        string? planTitle = null;
        if (r.MaintenancePlanId is > 0)
        {
            var plan = await _db.MaintenancePlans.FirstOrDefaultAsync(p => p.MaintenancePlanId == r.MaintenancePlanId, ct);
            if (plan is not null)
            {
                planTitle = plan.Title;
                plan.LastMaintenanceDate = date;
                plan.NextMaintenanceDate = date.AddDays(plan.PeriodicityDays);
                plan.UpdatedDate = DateTime.UtcNow;
            }
        }
        await _db.SaveChangesAsync(ct);

        return new MaintenanceRecordDto(record.MaintenanceRecordId, record.AssetId, asset.AssetName, planTitle, date,
            record.Description, record.Cost, record.Vendor, record.PerformedBy);
    }

    public async Task<IReadOnlyList<MaintenanceRecordDto>> GetMaintenanceRecordsAsync(long? assetId, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var q = _db.MaintenanceRecords.AsNoTracking().Where(r => r.SiteId == siteId);
        if (assetId is > 0) q = q.Where(r => r.AssetId == assetId);
        return await q.OrderByDescending(r => r.MaintenanceDate).Take(300)
            .Select(r => new MaintenanceRecordDto(r.MaintenanceRecordId, r.AssetId, r.Asset!.AssetName, r.Plan!.Title,
                r.MaintenanceDate, r.Description, r.Cost, r.Vendor, r.PerformedBy)).ToListAsync(ct);
    }

    private void EnsureSite(long siteId)
    {
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && _user.SiteId != siteId)
            throw AppException.Forbidden("Bu siteye erişim yetkiniz yok.");
    }
}
