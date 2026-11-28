using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Entities;

namespace VillaSite360.Application.Features.Residents;

public class ResidentFilter : PageRequest
{
    public string? Search { get; set; }
    public bool? IsActive { get; set; } = true;
    public long? SiteId { get; set; }
}

public record OwnerListItemDto(long OwnerId, string FullName, string? Phone, string? Email, string VillaNos,
    decimal TotalShare, decimal Balance, bool IsActive, bool KvkkApproved);
public record OwnerVillaDto(long VillaOwnerId, long VillaId, string VillaNo, string? BlockName, decimal ShareRatio,
    DateTime StartDate, DateTime? EndDate, bool IsActive);
public record OwnerDetailDto(long OwnerId, string FullName, string? IdentityNumber, string? Phone, string? Email,
    string? Address, string? Notes, bool KvkkApproved, DateTime? KvkkApprovedDate, bool IsActive,
    IReadOnlyList<OwnerVillaDto> Villas, decimal Balance, decimal TotalDebt);

public record UpsertOwnerRequest(string FullName, string? IdentityNumber, string? Phone, string? Email,
    string? Address, string? Notes, bool KvkkApproved, bool IsActive = true, long? SiteId = null);

public record TenantListItemDto(long TenantId, string FullName, string? Phone, string? Email, string VillaNos,
    DateTime? ActiveSince, decimal Balance, bool IsActive);
public record TenantVillaDto(long VillaTenantId, long VillaId, string VillaNo, string? BlockName, DateTime StartDate,
    DateTime? EndDate, decimal? RentAmount, bool IsActive);
public record TenantDetailDto(long TenantId, string FullName, string? IdentityNumber, string? Phone, string? Email,
    string? Notes, bool KvkkApproved, bool IsActive, IReadOnlyList<TenantVillaDto> Villas, decimal Balance);
public record UpsertTenantRequest(string FullName, string? IdentityNumber, string? Phone, string? Email,
    string? Notes, bool KvkkApproved, bool IsActive = true, long? SiteId = null);

public record AssignOwnerRequest(long OwnerId, decimal ShareRatio, DateTime? StartDate);
public record AssignTenantRequest(long TenantId, DateTime? StartDate, decimal? RentAmount, decimal? DepositAmount);
public record EndRelationRequest(DateTime? EndDate);

public interface IResidentService
{
    Task<PagedResult<OwnerListItemDto>> GetOwnersAsync(ResidentFilter filter, CancellationToken ct = default);
    Task<OwnerDetailDto> GetOwnerAsync(long id, CancellationToken ct = default);
    Task<OwnerDetailDto> CreateOwnerAsync(UpsertOwnerRequest request, CancellationToken ct = default);
    Task<OwnerDetailDto> UpdateOwnerAsync(long id, UpsertOwnerRequest request, CancellationToken ct = default);
    Task DeleteOwnerAsync(long id, CancellationToken ct = default);
    Task AssignOwnerAsync(long villaId, AssignOwnerRequest request, CancellationToken ct = default);
    Task EndOwnerAsync(long villaOwnerId, EndRelationRequest request, CancellationToken ct = default);

    Task<PagedResult<TenantListItemDto>> GetTenantsAsync(ResidentFilter filter, CancellationToken ct = default);
    Task<TenantDetailDto> GetTenantAsync(long id, CancellationToken ct = default);
    Task<TenantDetailDto> CreateTenantAsync(UpsertTenantRequest request, CancellationToken ct = default);
    Task<TenantDetailDto> UpdateTenantAsync(long id, UpsertTenantRequest request, CancellationToken ct = default);
    Task DeleteTenantAsync(long id, CancellationToken ct = default);
    Task AssignTenantAsync(long villaId, AssignTenantRequest request, CancellationToken ct = default);
    Task EndTenantAsync(long villaTenantId, EndRelationRequest request, CancellationToken ct = default);
}

public class ResidentService : IResidentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public ResidentService(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }

    // ---------------- OWNERS ----------------
    public async Task<PagedResult<OwnerListItemDto>> GetOwnersAsync(ResidentFilter filter, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(filter.SiteId, _user);
        var q = _db.Owners.AsNoTracking().Where(o => o.SiteId == siteId);
        if (filter.IsActive.HasValue) q = q.Where(o => o.IsActive == filter.IsActive);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim().ToLower();
            q = q.Where(o => o.FullName.ToLower().Contains(s) || (o.Phone ?? "").Contains(s) || (o.Email ?? "").ToLower().Contains(s)
                || o.Villas.Any(v => v.Villa!.VillaNo.ToLower().Contains(s)));
        }
        q = q.OrderBy(o => o.FullName);

        var total = await q.CountAsync(ct);
        var owners = await q.Skip(filter.Skip).Take(filter.PageSize).Select(o => new
        {
            o.OwnerId, o.FullName, o.Phone, o.Email, o.IsActive, o.KvkkApproved,
            Villas = o.Villas.Where(v => !v.IsDeleted).Select(v => new { v.VillaId, v.Villa!.VillaNo, v.ShareRatio, v.IsActive })
        }).ToListAsync(ct);

        var ownerIds = owners.Select(o => o.OwnerId).ToList();
        var balances = await GetBalancesByOwnerAsync(ownerIds, ct);

        return new PagedResult<OwnerListItemDto>
        {
            Items = owners.Select(o => new OwnerListItemDto(o.OwnerId, o.FullName, o.Phone, o.Email,
                string.Join(", ", o.Villas.Select(v => v.VillaNo).Distinct()),
                o.Villas.Where(v => v.IsActive).Sum(v => v.ShareRatio), balances.GetValueOrDefault(o.OwnerId),
                o.IsActive, o.KvkkApproved)).ToList(),
            Page = filter.Page, PageSize = filter.PageSize, TotalCount = total
        };
    }

    private async Task<Dictionary<long, decimal>> GetBalancesByOwnerAsync(List<long> ownerIds, CancellationToken ct)
    {
        if (ownerIds.Count == 0) return new();
        var accounts = await _db.Accounts.AsNoTracking()
            .Where(a => a.OwnerId != null && ownerIds.Contains(a.OwnerId.Value) && a.VillaId != null)
            .Select(a => new { a.AccountId, a.OwnerId, a.OpeningBalance }).ToListAsync(ct);
        if (accounts.Count == 0) return new();

        var accountIds = accounts.Select(a => a.AccountId).ToList();
        var nets = await _db.AccountTransactions.AsNoTracking()
            .Where(t => accountIds.Contains(t.AccountId))
            .GroupBy(t => t.AccountId)
            .Select(g => new { AccountId = g.Key, Net = g.Sum(t => (double)(t.DebitAmount - t.CreditAmount)) })
            .ToListAsync(ct);
        var netMap = nets.ToDictionary(x => x.AccountId, x => (decimal)x.Net);

        var result = new Dictionary<long, decimal>();
        foreach (var a in accounts)
        {
            var ownerId = a.OwnerId!.Value;
            if (!a.OwnerId.HasValue) continue;
            result[ownerId] = result.GetValueOrDefault(ownerId) + a.OpeningBalance + netMap.GetValueOrDefault(a.AccountId);
        }
        return result;
    }

    public async Task<OwnerDetailDto> GetOwnerAsync(long id, CancellationToken ct = default)
    {
        var o = await _db.Owners.AsNoTracking().Include(x => x.Villas).ThenInclude(v => v.Villa!).ThenInclude(v => v.Block)
            .FirstOrDefaultAsync(x => x.OwnerId == id, ct)
            ?? throw AppException.NotFound("Malik bulunamadı.");
        EnsureSite(o.SiteId);

        var accounts = await _db.Accounts.AsNoTracking().Where(a => a.OwnerId == id).ToListAsync(ct);
        var accountIds = accounts.Select(a => a.AccountId).ToList();
        var net = accountIds.Count == 0 ? 0m : (decimal)await _db.AccountTransactions.AsNoTracking()
            .Where(t => accountIds.Contains(t.AccountId)).SumAsync(t => (double)(t.DebitAmount - t.CreditAmount), ct);

        var dues = await _db.Dues.AsNoTracking().Where(d => d.Villa!.Owners.Any(vo => vo.OwnerId == id && vo.IsActive))
            .Where(d => d.Status == Domain.Enums.DueStatus.Open || d.Status == Domain.Enums.DueStatus.PartiallyPaid)
            .SumAsync(d => (double)(d.Amount + d.InterestAmount - d.PaidAmount), ct);

        var villas = o.Villas.Select(v => new OwnerVillaDto(v.VillaOwnerId, v.VillaId, v.Villa?.VillaNo ?? "",
            v.Villa?.Block?.Name, v.ShareRatio, v.StartDate, v.EndDate, v.IsActive)).ToList();

        return new OwnerDetailDto(o.OwnerId, o.FullName, o.IdentityNumber, o.Phone, o.Email, o.Address, o.Notes,
            o.KvkkApproved, o.KvkkApprovedDate, o.IsActive, villas, net + accounts.Sum(a => a.OpeningBalance), (decimal)dues);
    }

    public async Task<OwnerDetailDto> CreateOwnerAsync(UpsertOwnerRequest r, CancellationToken ct = default)
    {
        ValidatePerson(r.FullName);
        var owner = new Owner
        {
            SiteId = Scope.SiteId(r.SiteId, _user), FullName = r.FullName.Trim(), IdentityNumber = r.IdentityNumber,
            Phone = r.Phone, Email = r.Email, Address = r.Address, Notes = r.Notes,
            KvkkApproved = r.KvkkApproved, KvkkApprovedDate = r.KvkkApproved ? DateTime.UtcNow : null,
            IsActive = r.IsActive, CreatedUserId = _user.UserId
        };
        _db.Owners.Add(owner);
        await _db.SaveChangesAsync(ct);
        return await GetOwnerAsync(owner.OwnerId, ct);
    }

    public async Task<OwnerDetailDto> UpdateOwnerAsync(long id, UpsertOwnerRequest r, CancellationToken ct = default)
    {
        var owner = await _db.Owners.FirstOrDefaultAsync(x => x.OwnerId == id, ct) ?? throw AppException.NotFound("Malik bulunamadı.");
        EnsureSite(owner.SiteId);
        ValidatePerson(r.FullName);
        owner.FullName = r.FullName.Trim();
        owner.IdentityNumber = r.IdentityNumber;
        owner.Phone = r.Phone;
        owner.Email = r.Email;
        owner.Address = r.Address;
        owner.Notes = r.Notes;
        if (r.KvkkApproved && !owner.KvkkApproved) owner.KvkkApprovedDate = DateTime.UtcNow;
        owner.KvkkApproved = r.KvkkApproved;
        owner.IsActive = r.IsActive;
        owner.UpdatedDate = DateTime.UtcNow;
        owner.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);
        return await GetOwnerAsync(id, ct);
    }

    public async Task DeleteOwnerAsync(long id, CancellationToken ct = default)
    {
        var owner = await _db.Owners.FirstOrDefaultAsync(x => x.OwnerId == id, ct) ?? throw AppException.NotFound("Malik bulunamadı.");
        EnsureSite(owner.SiteId);
        var hasActive = await _db.VillaOwners.AnyAsync(v => v.OwnerId == id && v.IsActive, ct);
        if (hasActive) throw AppException.Conflict("Aktif villa ilişkisi bulunan malik silinemez. Önce ilişkiyi sonlandırın.");
        owner.IsDeleted = true;
        owner.IsActive = false;
        owner.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task AssignOwnerAsync(long villaId, AssignOwnerRequest r, CancellationToken ct = default)
    {
        var villa = await _db.Villas.FirstOrDefaultAsync(v => v.VillaId == villaId, ct) ?? throw AppException.NotFound("Villa bulunamadı.");
        EnsureSite(villa.SiteId);
        if (r.ShareRatio <= 0 || r.ShareRatio > 100) throw new AppException("Hisse oranı 0-100 aralığında olmalıdır.");

        var activeShare = await _db.VillaOwners.Where(v => v.VillaId == villaId && v.IsActive && !v.IsDeleted)
            .SumAsync(v => (double)v.ShareRatio, ct);
        if (activeShare + (double)r.ShareRatio > 100.01)
            throw AppException.Conflict($"Aktif hisse toplamı %100'ü aşamaz. Kalan: %{100 - activeShare:0.##}");

        var owner = await _db.Owners.FirstOrDefaultAsync(o => o.OwnerId == r.OwnerId, ct) ?? throw AppException.NotFound("Malik bulunamadı.");

        if (await _db.VillaOwners.AnyAsync(v => v.VillaId == villaId && v.OwnerId == r.OwnerId && v.IsActive, ct))
            throw AppException.Conflict("Bu malik zaten aktif olarak bu villaya bağlı.");

        _db.VillaOwners.Add(new VillaOwner
        {
            SiteId = villa.SiteId, VillaId = villaId, OwnerId = r.OwnerId,
            ShareRatio = r.ShareRatio, StartDate = (r.StartDate ?? DateTime.UtcNow).Date,
            IsActive = true, CreatedUserId = _user.UserId
        });

        var hasVillaAccount = await _db.Accounts.AnyAsync(a => a.VillaId == villaId && a.OwnerId == r.OwnerId, ct);
        if (!hasVillaAccount)
        {
            _db.Accounts.Add(new Account
            {
                SiteId = villa.SiteId, VillaId = villaId, OwnerId = r.OwnerId,
                AccountNo = $"{villa.VillaNo}-M{owner.OwnerId}", Name = $"{owner.FullName} - Villa {villa.VillaNo} Malik Cari",
                AccountType = Domain.Enums.AccountType.Owner, CreatedUserId = _user.UserId
            });
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task EndOwnerAsync(long villaOwnerId, EndRelationRequest r, CancellationToken ct = default)
    {
        var vo = await _db.VillaOwners.FirstOrDefaultAsync(v => v.VillaOwnerId == villaOwnerId, ct)
                 ?? throw AppException.NotFound("İlişki bulunamadı.");
        EnsureSite(vo.SiteId);
        vo.IsActive = false;
        vo.EndDate = (r.EndDate ?? DateTime.UtcNow).Date;
        vo.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    // ---------------- TENANTS ----------------
    public async Task<PagedResult<TenantListItemDto>> GetTenantsAsync(ResidentFilter filter, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(filter.SiteId, _user);
        var q = _db.Tenants.AsNoTracking().Where(t => t.SiteId == siteId);
        if (filter.IsActive.HasValue) q = q.Where(t => t.IsActive == filter.IsActive);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim().ToLower();
            q = q.Where(t => t.FullName.ToLower().Contains(s) || (t.Phone ?? "").Contains(s)
                || t.Villas.Any(v => v.Villa!.VillaNo.ToLower().Contains(s)));
        }
        q = q.OrderBy(t => t.FullName);
        var total = await q.CountAsync(ct);
        var tenants = await q.Skip(filter.Skip).Take(filter.PageSize).Select(t => new
        {
            t.TenantId, t.FullName, t.Phone, t.Email, t.IsActive,
            Villas = t.Villas.Where(v => !v.IsDeleted).Select(v => new { v.Villa!.VillaNo, v.StartDate, v.IsActive })
        }).ToListAsync(ct);

        var ids = tenants.Select(t => t.TenantId).ToList();
        var balances = await GetBalancesByTenantAsync(ids, ct);

        return new PagedResult<TenantListItemDto>
        {
            Items = tenants.Select(t => new TenantListItemDto(t.TenantId, t.FullName, t.Phone, t.Email,
                string.Join(", ", t.Villas.Select(v => v.VillaNo).Distinct()),
                t.Villas.Where(v => v.IsActive).OrderByDescending(v => v.StartDate).Select(v => (DateTime?)v.StartDate).FirstOrDefault(),
                balances.GetValueOrDefault(t.TenantId), t.IsActive)).ToList(),
            Page = filter.Page, PageSize = filter.PageSize, TotalCount = total
        };
    }

    private async Task<Dictionary<long, decimal>> GetBalancesByTenantAsync(List<long> tenantIds, CancellationToken ct)
    {
        if (tenantIds.Count == 0) return new();
        var accounts = await _db.Accounts.AsNoTracking()
            .Where(a => a.TenantId != null && tenantIds.Contains(a.TenantId.Value))
            .Select(a => new { a.AccountId, a.TenantId, a.OpeningBalance }).ToListAsync(ct);
        if (accounts.Count == 0) return new();
        var accountIds = accounts.Select(a => a.AccountId).ToList();
        var nets = await _db.AccountTransactions.AsNoTracking().Where(t => accountIds.Contains(t.AccountId))
            .GroupBy(t => t.AccountId)
            .Select(g => new { AccountId = g.Key, Net = g.Sum(t => (double)(t.DebitAmount - t.CreditAmount)) }).ToListAsync(ct);
        var map = nets.ToDictionary(x => x.AccountId, x => (decimal)x.Net);
        var result = new Dictionary<long, decimal>();
        foreach (var a in accounts)
        {
            var key = a.TenantId!.Value;
            result[key] = result.GetValueOrDefault(key) + a.OpeningBalance + map.GetValueOrDefault(a.AccountId);
        }
        return result;
    }

    public async Task<TenantDetailDto> GetTenantAsync(long id, CancellationToken ct = default)
    {
        var t = await _db.Tenants.AsNoTracking().Include(x => x.Villas).ThenInclude(v => v.Villa!).ThenInclude(v => v.Block)
            .FirstOrDefaultAsync(x => x.TenantId == id, ct) ?? throw AppException.NotFound("Kiracı bulunamadı.");
        EnsureSite(t.SiteId);

        var accounts = await _db.Accounts.AsNoTracking().Where(a => a.TenantId == id).ToListAsync(ct);
        var accountIds = accounts.Select(a => a.AccountId).ToList();
        var net = accountIds.Count == 0 ? 0m : (decimal)await _db.AccountTransactions.AsNoTracking()
            .Where(x => accountIds.Contains(x.AccountId)).SumAsync(x => (double)(x.DebitAmount - x.CreditAmount), ct);

        return new TenantDetailDto(t.TenantId, t.FullName, t.IdentityNumber, t.Phone, t.Email, t.Notes, t.KvkkApproved, t.IsActive,
            t.Villas.Select(v => new TenantVillaDto(v.VillaTenantId, v.VillaId, v.Villa?.VillaNo ?? "", v.Villa?.Block?.Name,
                v.StartDate, v.EndDate, v.RentAmount, v.IsActive)).ToList(),
            net + accounts.Sum(a => a.OpeningBalance));
    }

    public async Task<TenantDetailDto> CreateTenantAsync(UpsertTenantRequest r, CancellationToken ct = default)
    {
        ValidatePerson(r.FullName);
        var tenant = new Tenant
        {
            SiteId = Scope.SiteId(r.SiteId, _user), FullName = r.FullName.Trim(), IdentityNumber = r.IdentityNumber,
            Phone = r.Phone, Email = r.Email, Notes = r.Notes, KvkkApproved = r.KvkkApproved,
            IsActive = r.IsActive, CreatedUserId = _user.UserId
        };
        _db.Tenants.Add(tenant);
        await _db.SaveChangesAsync(ct);
        return await GetTenantAsync(tenant.TenantId, ct);
    }

    public async Task<TenantDetailDto> UpdateTenantAsync(long id, UpsertTenantRequest r, CancellationToken ct = default)
    {
        var t = await _db.Tenants.FirstOrDefaultAsync(x => x.TenantId == id, ct) ?? throw AppException.NotFound("Kiracı bulunamadı.");
        EnsureSite(t.SiteId);
        ValidatePerson(r.FullName);
        t.FullName = r.FullName.Trim();
        t.IdentityNumber = r.IdentityNumber;
        t.Phone = r.Phone;
        t.Email = r.Email;
        t.Notes = r.Notes;
        t.KvkkApproved = r.KvkkApproved;
        t.IsActive = r.IsActive;
        t.UpdatedDate = DateTime.UtcNow;
        t.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);
        return await GetTenantAsync(id, ct);
    }

    public async Task DeleteTenantAsync(long id, CancellationToken ct = default)
    {
        var t = await _db.Tenants.FirstOrDefaultAsync(x => x.TenantId == id, ct) ?? throw AppException.NotFound("Kiracı bulunamadı.");
        EnsureSite(t.SiteId);
        if (await _db.VillaTenants.AnyAsync(v => v.TenantId == id && v.IsActive, ct))
            throw AppException.Conflict("Aktif kira ilişkisi bulunan kiracı silinemez.");
        t.IsDeleted = true;
        t.IsActive = false;
        t.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task AssignTenantAsync(long villaId, AssignTenantRequest r, CancellationToken ct = default)
    {
        var villa = await _db.Villas.FirstOrDefaultAsync(v => v.VillaId == villaId, ct) ?? throw AppException.NotFound("Villa bulunamadı.");
        EnsureSite(villa.SiteId);
        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.TenantId == r.TenantId, ct) ?? throw AppException.NotFound("Kiracı bulunamadı.");

        var start = (r.StartDate ?? DateTime.UtcNow).Date;
        var actives = await _db.VillaTenants.Where(v => v.VillaId == villaId && v.IsActive && !v.IsDeleted).ToListAsync(ct);
        foreach (var a in actives)
        {
            a.IsActive = false;
            a.EndDate = start.AddDays(-1);
            a.UpdatedDate = DateTime.UtcNow;
        }

        _db.VillaTenants.Add(new VillaTenant
        {
            SiteId = villa.SiteId, VillaId = villaId, TenantId = r.TenantId, StartDate = start,
            RentAmount = r.RentAmount, DepositAmount = r.DepositAmount, IsActive = true, CreatedUserId = _user.UserId
        });

        villa.IsOccupied = true;

        if (!await _db.Accounts.AnyAsync(a => a.VillaId == villaId && a.TenantId == r.TenantId, ct))
        {
            _db.Accounts.Add(new Account
            {
                SiteId = villa.SiteId, VillaId = villaId, TenantId = r.TenantId,
                AccountNo = $"{villa.VillaNo}-K{tenant.TenantId}", Name = $"{tenant.FullName} - Villa {villa.VillaNo} Kiracı Cari",
                AccountType = Domain.Enums.AccountType.Tenant, CreatedUserId = _user.UserId
            });
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task EndTenantAsync(long villaTenantId, EndRelationRequest r, CancellationToken ct = default)
    {
        var vt = await _db.VillaTenants.FirstOrDefaultAsync(v => v.VillaTenantId == villaTenantId, ct)
                 ?? throw AppException.NotFound("Kira ilişkisi bulunamadı.");
        EnsureSite(vt.SiteId);
        vt.IsActive = false;
        vt.EndDate = (r.EndDate ?? DateTime.UtcNow).Date;
        vt.UpdatedDate = DateTime.UtcNow;

        var villa = await _db.Villas.FirstOrDefaultAsync(v => v.VillaId == vt.VillaId, ct);
        if (villa is not null)
        {
            var stillActive = await _db.VillaTenants.AnyAsync(v => v.VillaId == vt.VillaId && v.IsActive && v.VillaTenantId != villaTenantId, ct);
            villa.IsOccupied = stillActive;
        }
        await _db.SaveChangesAsync(ct);
    }

    private static void ValidatePerson(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new AppException("Ad soyad zorunludur.", 400, new() { ["fullName"] = new[] { "Ad soyad zorunludur." } });
    }

    private void EnsureSite(long siteId)
    {
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && _user.SiteId != siteId)
            throw AppException.Forbidden("Bu siteye erişim yetkiniz yok.");
    }
}
