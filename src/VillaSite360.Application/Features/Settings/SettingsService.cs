using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.Auth;
using VillaSite360.Application.Features.Integrations;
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
    List<string> Roles, long? VillaId = null, string? Password = null);
public record ChangePasswordRequest(string? CurrentPassword, string NewPassword);
public record PermissionInfoDto(string Code, string Name, string Group);
public record RoleMemberDto(long UserId, string FullName, string Email, bool IsActive);
public record RoleDto(long RoleId, string RoleName, string? Description, bool IsSystem, int UserCount,
    IReadOnlyList<string> Permissions, IReadOnlyList<RoleMemberDto> Users);
public record UpsertRoleRequest(string RoleName, string? Description, List<string> Permissions);
public record AssignRoleUsersRequest(List<long> UserIds);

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
    Task<IReadOnlyList<PermissionInfoDto>> GetPermissionsAsync(CancellationToken ct = default);
    Task<RoleDto> CreateRoleAsync(UpsertRoleRequest request, CancellationToken ct = default);
    Task<RoleDto> UpdateRoleAsync(long roleId, UpsertRoleRequest request, CancellationToken ct = default);
    Task DeleteRoleAsync(long roleId, CancellationToken ct = default);
    Task<RoleDto> SetRoleUsersAsync(long roleId, AssignRoleUsersRequest request, CancellationToken ct = default);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct = default);
}

public class SettingsService : ISettingsService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IPasswordHasher _hasher;
    private readonly IExternalDataService _externalData;

    public SettingsService(IApplicationDbContext db, ICurrentUser user, IPasswordHasher hasher, IExternalDataService externalData)
    {
        _db = db; _user = user; _hasher = hasher; _externalData = externalData;
    }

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
        var previousCity = s.City;
        var previousDistrict = s.District;
        var previousLatitude = s.Latitude;
        var previousLongitude = s.Longitude;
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
        var locationChanged = previousCity != r.City || previousDistrict != r.District ||
                              previousLatitude != r.Latitude || previousLongitude != r.Longitude;
        s.UpdatedDate = DateTime.UtcNow;
        s.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);
        if (locationChanged) _externalData.InvalidateWeatherCache(resolved);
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
        var userName = string.IsNullOrWhiteSpace(r.UserName) ? email : r.UserName.Trim();
        if (await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.SiteId == siteId && u.Email.ToLower() == email, ct))
            throw AppException.Conflict("Bu e-posta bu sitede zaten kullanılıyor.");
        if (await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.SiteId == siteId && u.UserName.ToLower() == userName.ToLower(), ct))
            throw AppException.Conflict("Bu kullanıcı adı bu sitede zaten kullanılıyor.");

        var roleNames = (r.Roles ?? new List<string>()).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
        if (roleNames.Count == 0) throw new AppException("En az bir rol seçilmelidir.");
        var roles = await LoadAssignableRolesAsync(roleNames, ct);

        var user = new User
        {
            SiteId = siteId, FullName = r.FullName.Trim(), Email = email, UserName = userName,
            PasswordHash = _hasher.Hash(r.Password), Phone = r.Phone, IsActive = true,
            VillaId = r.VillaId, OwnerId = r.OwnerId, TenantId = r.TenantId, CreatedUserId = _user.UserId
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        foreach (var role in roles)
            _db.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = role.RoleId, CreatedUserId = _user.UserId });
        await _db.SaveChangesAsync(ct);

        return (await GetUsersAsync(ct)).First(u => u.UserId == user.UserId);
    }

    public async Task<AppUserDto> UpdateUserAsync(long id, UpdateUserRequest r, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == id, ct)
                   ?? throw AppException.NotFound("Kullanıcı bulunamadı.");
        EnsureSite(user.SiteId);

        var superAdminRole = await _db.Roles.FirstOrDefaultAsync(x => x.RoleName == "SuperAdmin", ct);
        var allLinks = await _db.UserRoles.IgnoreQueryFilters().Where(ur => ur.UserId == id).ToListAsync(ct);
        var targetRoleNames = await _db.UserRoles.AsNoTracking()
            .Where(ur => ur.UserId == id && !ur.IsDeleted)
            .Select(ur => ur.Role!.RoleName).ToListAsync(ct);
        var isSuperAdminUser = targetRoleNames.Contains("SuperAdmin");
        if (!_user.IsSuperAdmin && targetRoleNames.Any(name => name is "SuperAdmin" or "SitePresident"))
            throw AppException.Forbidden("SuperAdmin / SitePresident kullanıcıları yalnızca SuperAdmin düzenleyebilir.");

        var email = r.Email.Trim().ToLowerInvariant();
        var userName = r.UserName.Trim();
        if (await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.SiteId == user.SiteId && u.UserId != id && u.Email.ToLower() == email, ct))
            throw AppException.Conflict("Bu e-posta bu sitede zaten kullanılıyor.");
        if (await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.SiteId == user.SiteId && u.UserId != id && u.UserName.ToLower() == userName.ToLower(), ct))
            throw AppException.Conflict("Bu kullanıcı adı bu sitede zaten kullanılıyor.");
        if (id == _user.UserId && !r.IsActive) throw AppException.Conflict("Kendi hesabınızı pasife alamazsınız.");

        var roleNames = (r.Roles ?? new List<string>()).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
        if (roleNames.Count == 0) throw new AppException("En az bir rol seçilmelidir.");
        var roles = await LoadAssignableRolesAsync(roleNames, ct);
        var desiredRoleIds = roles.Select(x => x.RoleId).ToHashSet();

        if (superAdminRole is not null && isSuperAdminUser && !desiredRoleIds.Contains(superAdminRole.RoleId))
        {
            var otherAdmins = await _db.UserRoles.AsNoTracking()
                .CountAsync(ur => !ur.IsDeleted && ur.RoleId == superAdminRole.RoleId && ur.UserId != id && ur.User!.IsActive, ct);
            if (otherAdmins == 0) throw AppException.Conflict("Sistemde en az bir SuperAdmin kalmalıdır.");
        }

        user.FullName = r.FullName.Trim();
        user.Email = email;
        user.UserName = userName;
        user.Phone = r.Phone;
        user.IsActive = r.IsActive;
        user.VillaId = r.VillaId;
        if (!string.IsNullOrWhiteSpace(r.Password))
        {
            if (r.Password.Length < 6) throw new AppException("Yeni parola en az 6 karakter olmalıdır.");
            user.PasswordHash = _hasher.Hash(r.Password);
        }
        user.UpdatedDate = DateTime.UtcNow;
        user.UpdatedUserId = _user.UserId;

        foreach (var link in allLinks)
        {
            link.IsDeleted = !desiredRoleIds.Contains(link.RoleId);
            link.UpdatedDate = DateTime.UtcNow;
            link.UpdatedUserId = _user.UserId;
        }
        var existingRoleIds = allLinks.Select(x => x.RoleId).ToHashSet();
        foreach (var role in roles.Where(role => !existingRoleIds.Contains(role.RoleId)))
            _db.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = role.RoleId, CreatedUserId = _user.UserId });

        await _db.SaveChangesAsync(ct);
        return (await GetUsersAsync(ct)).First(u => u.UserId == user.UserId);
    }

    public async Task DeleteUserAsync(long id, CancellationToken ct = default)
    {
        if (id == _user.UserId) throw AppException.Conflict("Kendi hesabınızı silemezsiniz.");
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == id, ct) ?? throw AppException.NotFound("Kullanıcı bulunamadı.");
        EnsureSite(user.SiteId);

        var superAdminRole = await _db.Roles.FirstOrDefaultAsync(x => x.RoleName == "SuperAdmin", ct);
        if (!_user.IsSuperAdmin)
        {
            var privileged = await _db.UserRoles.AsNoTracking()
                .Where(ur => ur.UserId == id && !ur.IsDeleted)
                .Select(ur => ur.Role!.RoleName).ToListAsync(ct);
            if (privileged.Any(name => name is "SuperAdmin" or "SitePresident"))
                throw AppException.Forbidden("SuperAdmin / SitePresident kullanıcıları yalnızca SuperAdmin silebilir.");
        }

        if (superAdminRole is not null && await _db.UserRoles.AnyAsync(ur => ur.UserId == id && ur.RoleId == superAdminRole.RoleId, ct))
        {
            var otherAdmins = await _db.UserRoles.AsNoTracking()
                .CountAsync(ur => !ur.IsDeleted && ur.RoleId == superAdminRole.RoleId && ur.UserId != id && ur.User!.IsActive, ct);
            if (otherAdmins == 0) throw AppException.Conflict("Sistemde en az bir SuperAdmin kalmalıdır.");
        }

        user.IsDeleted = true;
        user.IsActive = false;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var roles = await _db.Roles.AsNoTracking()
            .Include(r => r.Permissions).ThenInclude(p => p.Permission)
            .Where(r => !r.IsDeleted && (r.SiteId == null || r.SiteId == siteId))
            .OrderBy(r => r.RoleName).ToListAsync(ct);

        var members = await _db.UserRoles.AsNoTracking()
            .Where(ur => !ur.IsDeleted && !ur.User!.IsDeleted && ur.User.SiteId == siteId)
            .Select(ur => new { ur.RoleId, ur.UserId, ur.User!.FullName, ur.User.Email, ur.User.IsActive })
            .ToListAsync(ct);

        return roles.Select(r =>
        {
            var roleMembers = members.Where(m => m.RoleId == r.RoleId)
                .Select(m => new RoleMemberDto(m.UserId, m.FullName, m.Email, m.IsActive)).ToList();
            return new RoleDto(r.RoleId, r.RoleName, r.Description, r.IsSystem, roleMembers.Count,
                r.Permissions.Where(p => !p.IsDeleted).Select(p => p.Permission!.Code).ToList(), roleMembers);
        }).ToList();
    }

    public async Task<IReadOnlyList<PermissionInfoDto>> GetPermissionsAsync(CancellationToken ct = default)
        => await _db.Permissions.AsNoTracking().Where(p => !p.IsDeleted)
            .OrderBy(p => p.Group).ThenBy(p => p.Name)
            .Select(p => new PermissionInfoDto(p.Code, p.Name, p.Group))
            .ToListAsync(ct);

    public async Task<RoleDto> CreateRoleAsync(UpsertRoleRequest r, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var name = (r.RoleName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name)) throw new AppException("Rol adı zorunludur.");
        if (await _db.Roles.IgnoreQueryFilters().AnyAsync(x => (x.SiteId == null || x.SiteId == siteId) && x.RoleName.ToLower() == name.ToLower(), ct))
            throw AppException.Conflict("Bu rol adı zaten kullanılıyor.");

        var permissionIds = await ValidatePermissionsAsync(r.Permissions ?? new List<string>(), ct);
        var role = new Role { SiteId = siteId, RoleName = name, Description = r.Description, IsSystem = false, CreatedUserId = _user.UserId };
        _db.Roles.Add(role);
        await _db.SaveChangesAsync(ct);

        foreach (var permissionId in permissionIds)
            _db.RolePermissions.Add(new RolePermission { RoleId = role.RoleId, PermissionId = permissionId, CreatedUserId = _user.UserId });
        await _db.SaveChangesAsync(ct);

        return (await GetRolesAsync(ct)).First(x => x.RoleId == role.RoleId);
    }

    public async Task<RoleDto> UpdateRoleAsync(long roleId, UpsertRoleRequest r, CancellationToken ct = default)
    {
        var role = await _db.Roles.FirstOrDefaultAsync(x => x.RoleId == roleId && !x.IsDeleted, ct)
                   ?? throw AppException.NotFound("Rol bulunamadı.");
        if (role.RoleName == "SuperAdmin")
            throw AppException.Conflict("SuperAdmin rolü değiştirilemez; tüm yetkilere sahiptir.");
        if (role.IsSystem && !_user.IsSuperAdmin)
            throw AppException.Forbidden("Sistem rollerini yalnızca SuperAdmin düzenleyebilir. Kendi özel rolünüzü oluşturabilirsiniz.");
        if (role.SiteId.HasValue && role.SiteId != Scope.SiteId(null, _user))
            throw AppException.Forbidden("Bu role erişim yetkiniz yok.");

        var name = (r.RoleName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name)) throw new AppException("Rol adı zorunludur.");
        if (role.IsSystem && !string.Equals(role.RoleName, name, StringComparison.Ordinal))
            throw AppException.Conflict("Sistem rolünün adı değiştirilemez.");
        if (!string.Equals(role.RoleName, name, StringComparison.Ordinal) &&
            await _db.Roles.IgnoreQueryFilters().AnyAsync(x => x.RoleName.ToLower() == name.ToLower() && x.RoleId != roleId, ct))
            throw AppException.Conflict("Bu rol adı zaten kullanılıyor.");

        var permissionIds = await ValidatePermissionsAsync(r.Permissions ?? new List<string>(), ct);
        if (!_user.IsSuperAdmin && !permissionIds.Any())
        {
            var assignedToActor = await _db.UserRoles.AnyAsync(ur => ur.UserId == _user.UserId && ur.RoleId == roleId && !ur.IsDeleted, ct);
            if (assignedToActor) throw AppException.Conflict("Kendi rolünüzden tüm yetkileri kaldıramazsınız.");
        }
        if (!_user.IsSuperAdmin)
        {
            var assignedToActor = await _db.UserRoles.AnyAsync(ur => ur.UserId == _user.UserId && ur.RoleId == roleId && !ur.IsDeleted, ct);
            var usersManageId = await _db.Permissions.Where(p => p.Code == PermissionCatalog.UsersManage)
                .Select(p => (long?)p.PermissionId).FirstOrDefaultAsync(ct);
            if (assignedToActor && usersManageId.HasValue && !permissionIds.Contains(usersManageId.Value))
                throw AppException.Conflict("Kendi rolünüzden kullanıcı yönetimi yetkisini kaldıramazsınız.");
        }
        role.RoleName = name;
        role.Description = r.Description;
        role.UpdatedDate = DateTime.UtcNow;
        role.UpdatedUserId = _user.UserId;

        var links = await _db.RolePermissions.IgnoreQueryFilters().Where(x => x.RoleId == roleId).ToListAsync(ct);
        foreach (var link in links)
        {
            link.IsDeleted = !permissionIds.Contains(link.PermissionId);
            link.UpdatedDate = DateTime.UtcNow;
            link.UpdatedUserId = _user.UserId;
        }
        var existing = links.Select(x => x.PermissionId).ToHashSet();
        foreach (var permissionId in permissionIds.Where(id => !existing.Contains(id)))
            _db.RolePermissions.Add(new RolePermission { RoleId = roleId, PermissionId = permissionId, CreatedUserId = _user.UserId });

        await _db.SaveChangesAsync(ct);
        return (await GetRolesAsync(ct)).First(x => x.RoleId == roleId);
    }

    public async Task DeleteRoleAsync(long roleId, CancellationToken ct = default)
    {
        var role = await _db.Roles.FirstOrDefaultAsync(x => x.RoleId == roleId && !x.IsDeleted, ct)
                   ?? throw AppException.NotFound("Rol bulunamadı.");
        if (role.IsSystem) throw AppException.Conflict("Sistem rolleri silinemez.");
        if (role.SiteId.HasValue && role.SiteId != Scope.SiteId(null, _user))
            throw AppException.Forbidden("Bu role erişim yetkiniz yok.");
        if (await _db.UserRoles.AnyAsync(ur => ur.RoleId == roleId && !ur.IsDeleted, ct))
            throw AppException.Conflict("Bu role atanmış kullanıcılar var. Önce atamaları kaldırın.");

        role.IsDeleted = true;
        role.UpdatedDate = DateTime.UtcNow;
        role.UpdatedUserId = _user.UserId;
        var links = await _db.RolePermissions.Where(x => x.RoleId == roleId).ToListAsync(ct);
        foreach (var link in links) link.IsDeleted = true;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<RoleDto> SetRoleUsersAsync(long roleId, AssignRoleUsersRequest r, CancellationToken ct = default)
    {
        var role = await _db.Roles.Include(x => x.Permissions).ThenInclude(p => p.Permission)
            .FirstOrDefaultAsync(x => x.RoleId == roleId && !x.IsDeleted, ct)
            ?? throw AppException.NotFound("Rol bulunamadı.");
        if (!_user.IsSuperAdmin && role.RoleName is "SuperAdmin" or "SitePresident")
            throw AppException.Forbidden("Bu rolü yönetme yetkiniz yok.");

        var siteId = Scope.SiteId(null, _user);
        var siteUserIds = await _db.Users.AsNoTracking().Where(u => u.SiteId == siteId && !u.IsDeleted)
            .Select(u => u.UserId).ToListAsync(ct);
        var target = (r.UserIds ?? new List<long>()).Where(id => siteUserIds.Contains(id)).ToHashSet();
        if (role.RoleName == "SuperAdmin" && target.Count == 0)
            throw AppException.Conflict("Sistemde en az bir SuperAdmin kalmalıdır.");

        var links = await _db.UserRoles.IgnoreQueryFilters()
            .Where(ur => ur.RoleId == roleId && siteUserIds.Contains(ur.UserId)).ToListAsync(ct);
        foreach (var link in links)
        {
            link.IsDeleted = !target.Contains(link.UserId);
            link.UpdatedDate = DateTime.UtcNow;
            link.UpdatedUserId = _user.UserId;
        }
        var existing = links.Select(x => x.UserId).ToHashSet();
        foreach (var userId in target.Where(id => !existing.Contains(id)))
            _db.UserRoles.Add(new UserRole { UserId = userId, RoleId = roleId, CreatedUserId = _user.UserId });

        await _db.SaveChangesAsync(ct);
        return (await GetRolesAsync(ct)).First(x => x.RoleId == roleId);
    }

    private async Task<List<long>> ValidatePermissionsAsync(IEnumerable<string> codes, CancellationToken ct)
    {
        var distinct = codes.Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().ToList();
        var permissionIds = await _db.Permissions.Where(p => distinct.Contains(p.Code) && !p.IsDeleted)
            .Select(p => p.PermissionId).ToListAsync(ct);
        if (permissionIds.Count != distinct.Count)
            throw new AppException("Geçersiz yetki kodu gönderildi.");

        if (!_user.IsSuperAdmin)
        {
            var missing = distinct.Where(code => !_user.Permissions.Contains(code)).ToList();
            if (missing.Count > 0)
                throw AppException.Forbidden($"Sahip olmadığınız yetkileri atayamazsınız: {string.Join(", ", missing.Take(5))}");
        }
        return permissionIds;
    }

    private async Task<List<Role>> LoadAssignableRolesAsync(List<string> roleNames, CancellationToken ct)
    {
        var siteId = Scope.SiteId(null, _user);
        var roles = await _db.Roles.Include(r => r.Permissions).ThenInclude(p => p.Permission)
            .Where(r => roleNames.Contains(r.RoleName) && !r.IsDeleted && (r.SiteId == null || r.SiteId == siteId)).ToListAsync(ct);
        if (roles.Count != roleNames.Count)
            throw new AppException("Geçersiz rol seçildi.");
        if (!_user.IsSuperAdmin)
        {
            if (roles.Any(r => r.RoleName is "SuperAdmin" or "SitePresident"))
                throw AppException.Forbidden("SuperAdmin veya SitePresident rolünü atama yetkiniz yok.");
            var roleCodes = roles.SelectMany(r => r.Permissions.Where(p => !p.IsDeleted).Select(p => p.Permission!.Code)).Distinct().ToList();
            var missing = roleCodes.Where(code => !_user.Permissions.Contains(code)).ToList();
            if (missing.Count > 0)
                throw AppException.Forbidden("Bu rolün yetkileri sizin yetkinizi aşıyor.");
        }
        return roles;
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
