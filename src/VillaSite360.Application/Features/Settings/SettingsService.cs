using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.Auth;
using VillaSite360.Domain.Entities;

namespace VillaSite360.Application.Features.Settings;

public record SiteDto(long SiteId, string Code, string Name, string? Address, string? City, string? District,
    double? Latitude, double? Longitude, string? Phone, string? Email, string? ManagerName, bool IsActive,
    int VillaCount, int BlockCount);
public record UpdateSiteRequest(string Name, string? Address, string? City, string? District, string? Phone,
    string? Email, string? ManagerName, bool IsActive, double? Latitude = null, double? Longitude = null);
public record CreateBlockRequest(string Name, string? Description);
public record BlockDetailDto(long BlockId, string Name, string? Description, int VillaCount, int OccupiedCount);

public record AppUserDto(long UserId, string FullName, string Email, string UserName, string? Phone,
    bool IsActive, DateTime? LastLoginDate, IReadOnlyList<string> Roles, string? VillaNo);
public record CreateUserRequest(string FullName, string Email, string UserName, string Password, string? Phone,
    List<string> Roles, long? VillaId = null, long? OwnerId = null, long? TenantId = null);
public record UpdateUserRequest(string FullName, string Email, string UserName, string? Phone, bool IsActive,
    List<string> Roles, long? VillaId = null);
public record ChangePasswordRequest(string? CurrentPassword, string NewPassword);
public record RoleDto(long RoleId, string RoleName, string? Description, int UserCount, IReadOnlyList<string> Permissions);

public interface ISettingsService
{
    Task<SiteDto> GetSiteAsync(long? siteId, CancellationToken ct = default);
    Task<SiteDto> UpdateSiteAsync(UpdateSiteRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<BlockDetailDto>> GetBlocksAsync(long? siteId, CancellationToken ct = default);
    Task<BlockDetailDto> CreateBlockAsync(CreateBlockRequest request, CancellationToken ct = default);
    Task<BlockDetailDto> UpdateBlockAsync(long id, CreateBlockRequest request, CancellationToken ct = default);
    Task DeleteBlockAsync(long id, CancellationToken ct = default);

    Task<IReadOnlyList<AppUserDto>> GetUsersAsync(CancellationToken ct = default);
    Task<AppUserDto> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<AppUserDto> UpdateUserAsync(long id, UpdateUserRequest request, CancellationToken ct = default);
    Task DeleteUserAsync(long id, CancellationToken ct = default);
    Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct = default);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct = default);
}

public class SettingsService : ISettingsService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IPasswordHasher _hasher;

    public SettingsService(IApplicationDbContext db, ICurrentUser user, IPasswordHasher hasher)
    { _db = db; _user = user; _hasher = hasher; }

    public async Task<SiteDto> GetSiteAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var s = await _db.Sites.AsNoTracking().FirstOrDefaultAsync(x => x.SiteId == resolved, ct)
                ?? throw AppException.NotFound("Site bulunamadı.");
        var villaCount = await _db.Villas.CountAsync(v => v.SiteId == resolved && !v.IsDeleted, ct);
        var blockCount = await _db.Blocks.CountAsync(b => b.SiteId == resolved, ct);
        return new SiteDto(s.SiteId, s.Code, s.Name, s.Address, s.City, s.District, s.Latitude, s.Longitude,
            s.Phone, s.Email, s.ManagerName, s.Status == Domain.Enums.SiteStatus.Active, villaCount, blockCount);
    }

    public async Task<SiteDto> UpdateSiteAsync(UpdateSiteRequest r, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(null, _user);
        var s = await _db.Sites.FirstOrDefaultAsync(x => x.SiteId == resolved, ct) ?? throw AppException.NotFound("Site bulunamadı.");
        s.Name = r.Name.Trim();
        s.Address = r.Address;
        s.City = r.City;
        s.District = r.District;
        s.Latitude = r.Latitude;
        s.Longitude = r.Longitude;
        s.Phone = r.Phone;
        s.Email = r.Email;
        s.ManagerName = r.ManagerName;
        s.Status = r.IsActive ? Domain.Enums.SiteStatus.Active : Domain.Enums.SiteStatus.Passive;
        s.UpdatedDate = DateTime.UtcNow;
        s.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);
        return await GetSiteAsync(resolved, ct);
    }

    public async Task<IReadOnlyList<BlockDetailDto>> GetBlocksAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        return await _db.Blocks.AsNoTracking().Where(b => b.SiteId == resolved).OrderBy(b => b.Name)
            .Select(b => new BlockDetailDto(b.BlockId, b.Name, b.Description,
                b.Villas.Count(v => !v.IsDeleted), b.Villas.Count(v => !v.IsDeleted && v.IsOccupied))).ToListAsync(ct);
    }

    public async Task<BlockDetailDto> CreateBlockAsync(CreateBlockRequest r, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) throw new AppException("Blok adı zorunludur.");
        var resolved = Scope.SiteId(null, _user);
        if (await _db.Blocks.AnyAsync(b => b.SiteId == resolved && b.Name == r.Name, ct))
            throw AppException.Conflict("Bu blok adı zaten kayıtlı.");
        var b = new Block { SiteId = resolved, Name = r.Name.Trim(), Description = r.Description, CreatedUserId = _user.UserId };
        _db.Blocks.Add(b);
        await _db.SaveChangesAsync(ct);
        return new BlockDetailDto(b.BlockId, b.Name, b.Description, 0, 0);
    }

    public async Task<BlockDetailDto> UpdateBlockAsync(long id, CreateBlockRequest r, CancellationToken ct = default)
    {
        var b = await _db.Blocks.FirstOrDefaultAsync(x => x.BlockId == id, ct) ?? throw AppException.NotFound("Blok bulunamadı.");
        b.Name = r.Name.Trim();
        b.Description = r.Description;
        b.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        var villaCount = await _db.Villas.CountAsync(v => v.BlockId == id && !v.IsDeleted, ct);
        var occupied = await _db.Villas.CountAsync(v => v.BlockId == id && !v.IsDeleted && v.IsOccupied, ct);
        return new BlockDetailDto(b.BlockId, b.Name, b.Description, villaCount, occupied);
    }

    public async Task DeleteBlockAsync(long id, CancellationToken ct = default)
    {
        var b = await _db.Blocks.FirstOrDefaultAsync(x => x.BlockId == id, ct) ?? throw AppException.NotFound("Blok bulunamadı.");
        if (await _db.Villas.AnyAsync(v => v.BlockId == id && !v.IsDeleted, ct))
            throw AppException.Conflict("Villa bulunan blok silinemez.");
        b.IsDeleted = true;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<AppUserDto>> GetUsersAsync(CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var users = await _db.Users.AsNoTracking().Where(u => u.SiteId == siteId)
            .Select(u => new
            {
                u.UserId, u.FullName, u.Email, u.UserName, u.Phone, u.IsActive, u.LastLoginDate, u.VillaId,
                Roles = u.Roles.Where(r => !r.IsDeleted).Select(r => r.Role!.RoleName).ToList()
            }).OrderBy(u => u.FullName).ToListAsync(ct);

        var villaNos = await _db.Villas.AsNoTracking().Where(v => v.SiteId == siteId)
            .Select(v => new { v.VillaId, v.VillaNo }).ToListAsync(ct);

        return users.Select(u => new AppUserDto(u.UserId, u.FullName, u.Email, u.UserName, u.Phone, u.IsActive,
            u.LastLoginDate, u.Roles, villaNos.FirstOrDefault(v => v.VillaId == u.VillaId)?.VillaNo)).ToList();
    }

    public async Task<AppUserDto> CreateUserAsync(CreateUserRequest r, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(r.Email) || string.IsNullOrWhiteSpace(r.Password))
            throw new AppException("E-posta ve parola zorunludur.");
        if (r.Password.Length < 6) throw new AppException("Parola en az 6 karakter olmalıdır.");
        var siteId = Scope.SiteId(null, _user);
        var email = r.Email.Trim().ToLowerInvariant();
        if (await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.SiteId == siteId && u.Email.ToLower() == email, ct))
            throw AppException.Conflict("Bu e-posta bu sitede zaten kullanılıyor.");

        var user = new User
        {
            SiteId = siteId, FullName = r.FullName.Trim(), Email = email,
            UserName = string.IsNullOrWhiteSpace(r.UserName) ? email : r.UserName.Trim(),
            PasswordHash = _hasher.Hash(r.Password), Phone = r.Phone, IsActive = true,
            VillaId = r.VillaId, OwnerId = r.OwnerId, TenantId = r.TenantId, CreatedUserId = _user.UserId
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        var roles = await _db.Roles.Where(x => r.Roles.Contains(x.RoleName)).ToListAsync(ct);
        foreach (var role in roles)
            _db.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = role.RoleId, CreatedUserId = _user.UserId });
        await _db.SaveChangesAsync(ct);

        return (await GetUsersAsync(ct)).First(u => u.UserId == user.UserId);
    }

    public async Task<AppUserDto> UpdateUserAsync(long id, UpdateUserRequest r, CancellationToken ct = default)
    {
        var user = await _db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.UserId == id, ct)
                   ?? throw AppException.NotFound("Kullanıcı bulunamadı.");
        EnsureSite(user.SiteId);
        user.FullName = r.FullName.Trim();
        user.Email = r.Email.Trim().ToLowerInvariant();
        user.UserName = r.UserName.Trim();
        user.Phone = r.Phone;
        user.IsActive = r.IsActive;
        user.VillaId = r.VillaId;
        user.UpdatedDate = DateTime.UtcNow;
        user.UpdatedUserId = _user.UserId;

        foreach (var ur in user.Roles) ur.IsDeleted = true;
        var roles = await _db.Roles.Where(x => r.Roles.Contains(x.RoleName)).ToListAsync(ct);
        var existing = user.Roles.Select(x => x.RoleId).ToHashSet();
        foreach (var role in roles.Where(role => !existing.Contains(role.RoleId)))
            _db.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = role.RoleId, CreatedUserId = _user.UserId });

        await _db.SaveChangesAsync(ct);
        return (await GetUsersAsync(ct)).First(u => u.UserId == user.UserId);
    }

    public async Task DeleteUserAsync(long id, CancellationToken ct = default)
    {
        if (id == _user.UserId) throw AppException.Conflict("Kendi hesabınızı silemezsiniz.");
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == id, ct) ?? throw AppException.NotFound("Kullanıcı bulunamadı.");
        EnsureSite(user.SiteId);
        user.IsDeleted = true;
        user.IsActive = false;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct = default)
    {
        var roles = await _db.Roles.AsNoTracking().Include(r => r.Permissions).ThenInclude(p => p.Permission)
            .OrderBy(r => r.RoleName).ToListAsync(ct);
        var counts = await _db.UserRoles.AsNoTracking().Where(ur => !ur.IsDeleted)
            .GroupBy(ur => ur.RoleId).Select(g => new { RoleId = g.Key, Count = g.Count() }).ToListAsync(ct);
        return roles.Select(r => new RoleDto(r.RoleId, r.RoleName, r.Description,
            counts.FirstOrDefault(c => c.RoleId == r.RoleId)?.Count ?? 0,
            r.Permissions.Where(p => !p.IsDeleted).Select(p => p.Permission!.Code).ToList())).ToList();
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest r, CancellationToken ct = default)
    {
        var userId = _user.UserId ?? throw new AppException("Oturum bulunamadı.", 401);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId, ct) ?? throw AppException.NotFound("Kullanıcı bulunamadı.");
        if (!string.IsNullOrWhiteSpace(r.CurrentPassword) && !_hasher.Verify(r.CurrentPassword, user.PasswordHash))
            throw new AppException("Mevcut parola hatalı.");
        if (r.NewPassword.Length < 6) throw new AppException("Yeni parola en az 6 karakter olmalıdır.");
        user.PasswordHash = _hasher.Hash(r.NewPassword);
        user.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    private void EnsureSite(long siteId)
    {
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && _user.SiteId != siteId)
            throw AppException.Forbidden("Bu siteye erişim yetkiniz yok.");
    }
}
