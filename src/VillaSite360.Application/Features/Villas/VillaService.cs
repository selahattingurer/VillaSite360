using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Entities;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Application.Features.Villas;

public class VillaFilter : PageRequest
{
    public string? Search { get; set; }
    public long? BlockId { get; set; }
    public VillaStatus? Status { get; set; }
    public bool? HasDebt { get; set; }
    public bool? IsOccupied { get; set; }
    public long? SiteId { get; set; }
}

public record VillaListItemDto(
    long VillaId, string VillaNo, long? BlockId, string? BlockName,
    string? OwnerNames, string? TenantName, decimal? NetArea, decimal? GrossArea,
    VillaStatus Status, bool IsOccupied, decimal Balance);

public record VillaOwnerDto(long VillaOwnerId, long OwnerId, string FullName, string? Phone, string? Email,
    decimal ShareRatio, DateTime StartDate, DateTime? EndDate, bool IsActive);

public record VillaTenantDto(long VillaTenantId, long TenantId, string FullName, string? Phone, string? Email,
    DateTime StartDate, DateTime? EndDate, decimal? RentAmount, bool IsActive);

public record VehicleDto(long VehicleId, string Plate, string? Brand, string? Model, string? Color);

public record VillaAccountDto(long AccountId, string AccountNo, string Name, AccountType AccountType, decimal Balance);

public record VillaDueSummaryDto(decimal TotalDebt, decimal TotalPaid, int OpenDueCount, DateTime? OldestDueDate);

public record VillaDetailDto(
    long VillaId, string VillaNo, long SiteId, string SiteName, long? BlockId, string? BlockName,
    string? Address, decimal? NetArea, decimal? GrossArea, int? RoomCount, int? Floor,
    VillaStatus Status, bool IsOccupied, string? Notes,
    IReadOnlyList<VillaOwnerDto> Owners, IReadOnlyList<VillaTenantDto> Tenants,
    IReadOnlyList<VehicleDto> Vehicles, IReadOnlyList<VillaAccountDto> Accounts,
    VillaDueSummaryDto DueSummary);

public record CreateVillaRequest(string VillaNo, long? BlockId, string? Address, decimal? NetArea, decimal? GrossArea,
    int? RoomCount, int? Floor, VillaStatus Status = VillaStatus.Active, string? Notes = null, long? SiteId = null);

public record UpdateVillaRequest(string VillaNo, long? BlockId, string? Address, decimal? NetArea, decimal? GrossArea,
    int? RoomCount, int? Floor, VillaStatus Status, string? Notes);

public record VillaLookupDto(long VillaId, string VillaNo, string? BlockName);

public interface IVillaService
{
    Task<PagedResult<VillaListItemDto>> GetListAsync(VillaFilter filter, CancellationToken ct = default);
    Task<VillaDetailDto> GetAsync(long id, CancellationToken ct = default);
    Task<VillaDetailDto> CreateAsync(CreateVillaRequest request, CancellationToken ct = default);
    Task<VillaDetailDto> UpdateAsync(long id, UpdateVillaRequest request, CancellationToken ct = default);
    Task DeleteAsync(long id, CancellationToken ct = default);
    Task<IReadOnlyList<VillaLookupDto>> LookupAsync(string? search, CancellationToken ct = default);
    Task<IReadOnlyList<BlockDto>> GetBlocksAsync(long? siteId, CancellationToken ct = default);
}

public record BlockDto(long BlockId, string Name, int VillaCount);

public class VillaService : IVillaService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public VillaService(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }

    public async Task<PagedResult<VillaListItemDto>> GetListAsync(VillaFilter filter, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(filter.SiteId, _user);
        var q = _db.Villas.AsNoTracking().Where(v => v.SiteId == siteId);

        if (_user.VillaId is > 0) q = q.Where(v => v.VillaId == _user.VillaId);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim().ToLower();
            q = q.Where(v => v.VillaNo.ToLower().Contains(s)
                || v.Owners.Any(o => o.IsActive && o.Owner!.FullName.ToLower().Contains(s))
                || v.Tenants.Any(t => t.IsActive && t.Tenant!.FullName.ToLower().Contains(s)));
        }
        if (filter.BlockId is > 0) q = q.Where(v => v.BlockId == filter.BlockId);
        if (filter.Status.HasValue) q = q.Where(v => v.Status == filter.Status);
        if (filter.IsOccupied.HasValue) q = q.Where(v => v.IsOccupied == filter.IsOccupied);

        q = (filter.SortBy?.ToLower(), filter.SortDirection?.ToLower()) switch
        {
            ("villano", "desc") => q.OrderByDescending(v => v.VillaNo),
            ("blockname", "desc") => q.OrderByDescending(v => v.Block!.Name).ThenBy(v => v.VillaNo),
            ("blockname", _) => q.OrderBy(v => v.Block!.Name).ThenBy(v => v.VillaNo),
            ("status", "desc") => q.OrderByDescending(v => v.Status).ThenBy(v => v.VillaNo),
            ("status", _) => q.OrderBy(v => v.Status).ThenBy(v => v.VillaNo),
            _ => q.OrderBy(v => v.Block!.Name).ThenBy(v => v.VillaNo)
        };

        var total = await q.CountAsync(ct);
        var villas = await q.Skip(filter.Skip).Take(filter.PageSize)
            .Select(v => new
            {
                v.VillaId, v.VillaNo, v.BlockId, BlockName = v.Block!.Name,
                OwnerNames = v.Owners.Where(o => o.IsActive && !o.IsDeleted).Select(o => o.Owner!.FullName),
                TenantName = v.Tenants.Where(t => t.IsActive && !t.IsDeleted).Select(t => t.Tenant!.FullName).FirstOrDefault(),
                v.NetArea, v.GrossArea, v.Status, v.IsOccupied
            }).ToListAsync(ct);

        var ids = villas.Select(v => v.VillaId).ToList();
        var balances = await GetVillaBalancesAsync(ids, ct);

        var items = villas.Select(v => new VillaListItemDto(
            v.VillaId, v.VillaNo, v.BlockId, v.BlockName,
            v.OwnerNames.Any() ? string.Join(", ", v.OwnerNames) : null,
            v.TenantName, v.NetArea, v.GrossArea, v.Status, v.IsOccupied,
            balances.GetValueOrDefault(v.VillaId))).ToList();

        if (filter.HasDebt == true) items = items.Where(x => x.Balance > 0).ToList();

        return new PagedResult<VillaListItemDto>
        {
            Items = items, Page = filter.Page, PageSize = filter.PageSize,
            TotalCount = filter.HasDebt == true ? items.Count : total
        };
    }

    private async Task<Dictionary<long, decimal>> GetVillaBalancesAsync(List<long> villaIds, CancellationToken ct)
    {
        if (villaIds.Count == 0) return new();
        var openings = await _db.Accounts.AsNoTracking()
            .Where(a => a.VillaId != null && villaIds.Contains(a.VillaId.Value))
            .Select(a => new { a.AccountId, VillaId = a.VillaId!.Value, a.OpeningBalance })
            .ToListAsync(ct);
        var accountIds = openings.Select(a => a.AccountId).ToList();
        var moves = accountIds.Count == 0
            ? new List<AccountTransaction>()
            : await _db.AccountTransactions.AsNoTracking()
                .Where(t => accountIds.Contains(t.AccountId))
                .Select(t => new AccountTransaction { AccountId = t.AccountId, DebitAmount = t.DebitAmount, CreditAmount = t.CreditAmount })
                .ToListAsync(ct);

        var result = new Dictionary<long, decimal>();
        foreach (var a in openings)
            result[a.VillaId] = result.GetValueOrDefault(a.VillaId) + a.OpeningBalance;
        var accountVilla = openings.ToDictionary(a => a.AccountId, a => a.VillaId);
        foreach (var m in moves)
        {
            if (!accountVilla.TryGetValue(m.AccountId, out var villaId)) continue;
            result[villaId] = result.GetValueOrDefault(villaId) + m.DebitAmount - m.CreditAmount;
        }
        return result;
    }

    public async Task<VillaDetailDto> GetAsync(long id, CancellationToken ct = default)
    {
        var villa = await _db.Villas.AsNoTracking()
            .Include(v => v.Site).Include(v => v.Block)
            .Include(v => v.Owners).ThenInclude(o => o.Owner)
            .Include(v => v.Tenants).ThenInclude(t => t.Tenant)
            .Include(v => v.Vehicles)
            .FirstOrDefaultAsync(v => v.VillaId == id, ct)
            ?? throw AppException.NotFound("Villa bulunamadı.");

        EnsureScope(villa.SiteId);
        if (_user.VillaId is > 0 && villa.VillaId != _user.VillaId && !_user.IsSuperAdmin)
            throw AppException.Forbidden("Yalnızca kendi villanızın bilgilerini görüntüleyebilirsiniz.");

        var accounts = await _db.Accounts.AsNoTracking().Where(a => a.VillaId == id).ToListAsync(ct);
        var accountIds = accounts.Select(a => a.AccountId).ToList();
        var nets = await _db.AccountTransactions.AsNoTracking()
            .Where(t => accountIds.Contains(t.AccountId))
            .GroupBy(t => t.AccountId)
            .Select(g => new { AccountId = g.Key, Net = g.Sum(t => (double)(t.DebitAmount - t.CreditAmount)) })
            .ToListAsync(ct);
        var netMap = nets.ToDictionary(x => x.AccountId, x => (decimal)x.Net);

        var dues = await _db.Dues.AsNoTracking().Where(d => d.VillaId == id && d.Status != DueStatus.Cancelled).ToListAsync(ct);
        var summary = new VillaDueSummaryDto(
            dues.Sum(d => d.Amount + d.InterestAmount),
            dues.Sum(d => d.PaidAmount),
            dues.Count(d => d.Status is DueStatus.Open or DueStatus.PartiallyPaid),
            dues.Where(d => d.Status != DueStatus.Paid).OrderBy(d => d.DueDate).Select(d => (DateTime?)d.DueDate).FirstOrDefault());

        return new VillaDetailDto(
            villa.VillaId, villa.VillaNo, villa.SiteId, villa.Site?.Name ?? "", villa.BlockId, villa.Block?.Name,
            villa.Address, villa.NetArea, villa.GrossArea, villa.RoomCount, villa.Floor, villa.Status, villa.IsOccupied, villa.Notes,
            villa.Owners.OrderBy(o => o.Owner!.FullName).Select(o => new VillaOwnerDto(o.VillaOwnerId, o.OwnerId, o.Owner?.FullName ?? "",
                o.Owner?.Phone, o.Owner?.Email, o.ShareRatio, o.StartDate, o.EndDate, o.IsActive)).ToList(),
            villa.Tenants.OrderByDescending(t => t.StartDate).Select(t => new VillaTenantDto(t.VillaTenantId, t.TenantId, t.Tenant?.FullName ?? "",
                t.Tenant?.Phone, t.Tenant?.Email, t.StartDate, t.EndDate, t.RentAmount, t.IsActive)).ToList(),
            villa.Vehicles.Select(v => new VehicleDto(v.VehicleId, v.Plate, v.Brand, v.Model, v.Color)).ToList(),
            accounts.Select(a => new VillaAccountDto(a.AccountId, a.AccountNo, a.Name, a.AccountType,
                a.OpeningBalance + netMap.GetValueOrDefault(a.AccountId))).ToList(),
            summary);
    }

    public async Task<VillaDetailDto> CreateAsync(CreateVillaRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.VillaNo))
            throw new AppException("Villa numarası zorunludur.", 400,
                new() { ["villaNo"] = new[] { "Villa numarası zorunludur." } });

        var siteId = Scope.SiteId(request.SiteId, _user);
        var villaNo = request.VillaNo.Trim();

        if (await _db.Villas.AnyAsync(v => v.SiteId == siteId && v.VillaNo == villaNo, ct))
            throw AppException.Conflict($"'{villaNo}' villa numarası bu sitede zaten kayıtlı.");

        if (request.BlockId is > 0 && !await _db.Blocks.AnyAsync(b => b.BlockId == request.BlockId && b.SiteId == siteId, ct))
            throw new AppException("Blok bulunamadı.");

        var villa = new Villa
        {
            SiteId = siteId, VillaNo = villaNo, BlockId = request.BlockId, Address = request.Address,
            NetArea = request.NetArea, GrossArea = request.GrossArea, RoomCount = request.RoomCount,
            Floor = request.Floor, Status = request.Status, Notes = request.Notes,
            CreatedUserId = _user.UserId
        };
        _db.Villas.Add(villa);
        await _db.SaveChangesAsync(ct);

        _db.Accounts.Add(new Account
        {
            SiteId = siteId, VillaId = villa.VillaId, AccountNo = $"{villaNo}-CARI",
            Name = $"Villa {villaNo} Cari Hesabı", AccountType = AccountType.Villa, CreatedUserId = _user.UserId
        });
        await _db.SaveChangesAsync(ct);

        return await GetAsync(villa.VillaId, ct);
    }

    public async Task<VillaDetailDto> UpdateAsync(long id, UpdateVillaRequest request, CancellationToken ct = default)
    {
        var villa = await _db.Villas.FirstOrDefaultAsync(v => v.VillaId == id, ct)
            ?? throw AppException.NotFound("Villa bulunamadı.");
        EnsureScope(villa.SiteId);

        var villaNo = request.VillaNo.Trim();
        if (await _db.Villas.AnyAsync(v => v.SiteId == villa.SiteId && v.VillaNo == villaNo && v.VillaId != id, ct))
            throw AppException.Conflict($"'{villaNo}' villa numarası bu sitede zaten kayıtlı.");

        villa.VillaNo = villaNo;
        villa.BlockId = request.BlockId;
        villa.Address = request.Address;
        villa.NetArea = request.NetArea;
        villa.GrossArea = request.GrossArea;
        villa.RoomCount = request.RoomCount;
        villa.Floor = request.Floor;
        villa.Status = request.Status;
        villa.Notes = request.Notes;
        villa.UpdatedDate = DateTime.UtcNow;
        villa.UpdatedUserId = _user.UserId;

        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        var villa = await _db.Villas.FirstOrDefaultAsync(v => v.VillaId == id, ct)
            ?? throw AppException.NotFound("Villa bulunamadı.");
        EnsureScope(villa.SiteId);

        var openDebt = await _db.Dues.AnyAsync(d => d.VillaId == id &&
            (d.Status == DueStatus.Open || d.Status == DueStatus.PartiallyPaid), ct);
        if (openDebt)
            throw AppException.Conflict("Açık borcu bulunan villa pasife alınamaz. Önce borçları kapatın.");

        villa.IsDeleted = true;
        villa.Status = VillaStatus.Passive;
        villa.UpdatedDate = DateTime.UtcNow;
        villa.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<VillaLookupDto>> LookupAsync(string? search, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var q = _db.Villas.AsNoTracking().Where(v => v.SiteId == siteId);
        if (_user.VillaId is > 0) q = q.Where(v => v.VillaId == _user.VillaId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(v => v.VillaNo.ToLower().Contains(s));
        }
        return await q.OrderBy(v => v.VillaNo).Take(50)
            .Select(v => new VillaLookupDto(v.VillaId, v.VillaNo, v.Block!.Name)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<BlockDto>> GetBlocksAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        return await _db.Blocks.AsNoTracking().Where(b => b.SiteId == resolved)
            .OrderBy(b => b.Name)
            .Select(b => new BlockDto(b.BlockId, b.Name, b.Villas.Count(v => !v.IsDeleted)))
            .ToListAsync(ct);
    }

    private void EnsureScope(long siteId)
    {
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && _user.SiteId != siteId)
            throw AppException.Forbidden("Bu siteye erişim yetkiniz yok.");
    }
}
