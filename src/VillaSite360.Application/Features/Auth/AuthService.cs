using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Entities;

namespace VillaSite360.Application.Features.Auth;

public record LoginRequest(string Email, string Password, string? SiteCode = null);
public record RefreshRequest(string RefreshToken);

public record UserSessionDto(
    long UserId, string FullName, string Email, long SiteId, string SiteName, string SiteCode,
    long? VillaId, string? VillaNo, IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions);

public record LoginResponse(
    string AccessToken, string RefreshToken, DateTime AccessTokenExpiresAt, UserSessionDto User);

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, string? ip, string? userAgent, CancellationToken ct = default);
    Task<LoginResponse> RefreshAsync(string refreshToken, string? ip, CancellationToken ct = default);
    Task LogoutAsync(string? refreshToken, CancellationToken ct = default);
    Task<UserSessionDto> GetSessionAsync(CancellationToken ct = default);
}

public class AuthService : IAuthService
{
    private readonly IApplicationDbContext _db;
    private readonly IJwtTokenService _jwt;
    private readonly IPasswordHasher _hasher;
    private readonly ICurrentUser _currentUser;

    public AuthService(IApplicationDbContext db, IJwtTokenService jwt, IPasswordHasher hasher, ICurrentUser currentUser)
    {
        _db = db; _jwt = jwt; _hasher = hasher; _currentUser = currentUser;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, string? ip, string? userAgent, CancellationToken ct = default)
    {
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        long? siteFilter = null;
        if (!string.IsNullOrWhiteSpace(request.SiteCode))
        {
            var siteCode = request.SiteCode.Trim().ToLowerInvariant();
            var site = await _db.Sites.IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.Code.ToLower() == siteCode && !s.IsDeleted && s.Status == Domain.Enums.SiteStatus.Active, ct);
            if (site is null)
            {
                _db.LoginLogs.Add(new LoginLog { Email = email, IsSuccess = false, FailureReason = "Site bulunamadı", IpAddress = ip, UserAgent = userAgent });
                await _db.SaveChangesAsync(ct);
                throw new AppException("Site bulunamadı veya aktif değil.", 401);
            }
            siteFilter = site.SiteId;
        }

        var userQuery = _db.Users.IgnoreQueryFilters()
            .Include(u => u.Site)
            .Where(u => u.Email.ToLower() == email || u.UserName.ToLower() == email);
        if (siteFilter.HasValue) userQuery = userQuery.Where(u => u.SiteId == siteFilter.Value);
        var user = await userQuery.FirstOrDefaultAsync(ct);

        async Task LogAsync(bool ok, string? reason)
        {
            _db.LoginLogs.Add(new LoginLog
            {
                UserId = user?.UserId, Email = email, IsSuccess = ok,
                FailureReason = reason, IpAddress = ip, UserAgent = userAgent
            });
            await _db.SaveChangesAsync(ct);
        }

        if (user is null || user.IsDeleted)
        {
            await LogAsync(false, "Kullanıcı bulunamadı");
            throw new AppException("E-posta veya parola hatalı.", 401);
        }

        if (!user.IsActive)
        {
            await LogAsync(false, "Pasif kullanıcı");
            throw new AppException("Hesabınız pasif durumda. Site yönetimi ile görüşün.", 403);
        }

        if (user.LockedUntil.HasValue && user.LockedUntil > DateTime.UtcNow)
        {
            await LogAsync(false, "Hesap kilitli");
            throw new AppException("Çok fazla hatalı deneme nedeniyle hesap geçici olarak kilitlendi.", 429);
        }

        if (!_hasher.Verify(request.Password ?? string.Empty, user.PasswordHash))
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= 5)
            {
                user.LockedUntil = DateTime.UtcNow.AddMinutes(15);
                user.FailedLoginCount = 0;
            }
            await LogAsync(false, "Hatalı parola");
            throw new AppException("E-posta veya parola hatalı.", 401);
        }

        user.FailedLoginCount = 0;
        user.LockedUntil = null;
        user.LastLoginDate = DateTime.UtcNow;

        var (roles, permissions) = await GetRolesAndPermissionsAsync(user.UserId, ct);
        var (token, expires) = _jwt.CreateAccessToken(user, roles, permissions);
        var refresh = await IssueRefreshTokenAsync(user.UserId, ip, ct);

        _db.LoginLogs.Add(new LoginLog { UserId = user.UserId, Email = email, IsSuccess = true, IpAddress = ip, UserAgent = userAgent });
        await _db.SaveChangesAsync(ct);

        return new LoginResponse(token, refresh, expires, await BuildSessionAsync(user, ct));
    }

    public async Task<LoginResponse> RefreshAsync(string refreshToken, string? ip, CancellationToken ct = default)
    {
        var hash = _jwt.HashRefreshToken(refreshToken ?? string.Empty);
        var stored = await _db.RefreshTokens.Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (stored is null || stored.RevokedDate is not null || stored.ExpiresDate < DateTime.UtcNow)
            throw new AppException("Oturum süresi doldu, tekrar giriş yapın.", 401);

        var user = stored.User ?? await _db.Users.FirstOrDefaultAsync(u => u.UserId == stored.UserId, ct)
                   ?? throw new AppException("Kullanıcı bulunamadı.", 401);

        if (!user.IsActive) throw new AppException("Hesabınız pasif durumda.", 403);

        var (roles, permissions) = await GetRolesAndPermissionsAsync(user.UserId, ct);
        var (token, expires) = _jwt.CreateAccessToken(user, roles, permissions);

        stored.RevokedDate = DateTime.UtcNow;
        var newRefresh = _jwt.CreateRefreshToken();
        stored.ReplacedByTokenHash = _jwt.HashRefreshToken(newRefresh);
        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.UserId, TokenHash = stored.ReplacedByTokenHash,
            ExpiresDate = DateTime.UtcNow.AddDays(7), CreatedByIp = ip
        });
        await _db.SaveChangesAsync(ct);

        return new LoginResponse(token, newRefresh, expires, await BuildSessionAsync(user, ct));
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return;
        var hash = _jwt.HashRefreshToken(refreshToken);
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is null) return;
        stored.RevokedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<UserSessionDto> GetSessionAsync(CancellationToken ct = default)
    {
        var userId = _currentUser.UserId ?? throw new AppException("Oturum bulunamadı.", 401);
        var user = await _db.Users.Include(u => u.Site).FirstOrDefaultAsync(u => u.UserId == userId, ct)
                   ?? throw new AppException("Kullanıcı bulunamadı.", 401);
        return await BuildSessionAsync(user, ct);
    }

    private async Task<string> IssueRefreshTokenAsync(long userId, string? ip, CancellationToken ct)
    {
        var token = _jwt.CreateRefreshToken();
        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId, TokenHash = _jwt.HashRefreshToken(token),
            ExpiresDate = DateTime.UtcNow.AddDays(7), CreatedByIp = ip
        });
        await Task.CompletedTask;
        return token;
    }

    private async Task<(List<string> Roles, List<string> Permissions)> GetRolesAndPermissionsAsync(long userId, CancellationToken ct)
    {
        var roles = await _db.UserRoles.Where(x => x.UserId == userId)
            .Select(x => x.Role!.RoleName).ToListAsync(ct);

        var perms = await _db.UserRoles.Where(x => x.UserId == userId)
            .SelectMany(x => x.Role!.Permissions)
            .Select(x => x.Permission!.Code)
            .Distinct().ToListAsync(ct);

        return (roles, perms);
    }

    private async Task<UserSessionDto> BuildSessionAsync(User user, CancellationToken ct)
    {
        var (roles, permissions) = await GetRolesAndPermissionsAsync(user.UserId, ct);
        var site = user.Site ?? await _db.Sites.FirstOrDefaultAsync(s => s.SiteId == user.SiteId, ct);
        var siteName = site?.Name ?? "";
        var siteCode = site?.Code ?? "";
        var villaNo = user.VillaId is null ? null : await _db.Villas.Where(v => v.VillaId == user.VillaId).Select(v => v.VillaNo).FirstOrDefaultAsync(ct);
        return new UserSessionDto(user.UserId, user.FullName, user.Email, user.SiteId, siteName, siteCode,
            user.VillaId, villaNo, roles, permissions);
    }
}
