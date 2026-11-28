using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.Documents;
using VillaSite360.Domain.Entities;

namespace VillaSite360.Application.Features.Branding;

public record SiteBrandingDto(long SiteId, string Code, string Name, string? City, string? District,
    string PrimaryColor, string AccentColor, string? Tagline, string? LoginTitle, string? LoginSubtitle,
    string? WelcomeText, string? SupportEmail, string? SupportPhone, string? Address, string? WebsiteUrl,
    string? LogoUrl, string? HeroUrl, int VillaCount, int BlockCount, DateTime? UpdatedAt);

public record PublicSiteSummaryDto(string Code, string Name, string? City, string? District, string? LogoUrl);

public record UpdateSiteBrandingRequest(string PrimaryColor, string AccentColor, string? Tagline,
    string? LoginTitle, string? LoginSubtitle, string? WelcomeText, string? SupportEmail, string? SupportPhone,
    string? Address, string? WebsiteUrl);

public record BrandingImageResult(Stream Stream, string ContentType, string FileName);

public interface ISiteBrandingService
{
    Task<SiteBrandingDto> GetPublicAsync(string? code, string? host, CancellationToken ct = default);
    Task<IReadOnlyList<PublicSiteSummaryDto>> GetPublicSitesAsync(CancellationToken ct = default);
    Task<SiteBrandingDto> GetAdminAsync(CancellationToken ct = default);
    Task<SiteBrandingDto> UpdateAsync(UpdateSiteBrandingRequest request, CancellationToken ct = default);
    Task<SiteBrandingDto> UploadImageAsync(string kind, Stream stream, string fileName, string contentType, long size,
        CancellationToken ct = default);
    Task<SiteBrandingDto> DeleteImageAsync(string kind, CancellationToken ct = default);
    Task<BrandingImageResult> GetImageAsync(long siteId, string kind, CancellationToken ct = default);
}

public class SiteBrandingService : ISiteBrandingService
{
    private static readonly string[] AllowedExtensions = { ".png", ".jpg", ".jpeg", ".webp", ".svg" };
    private static readonly Regex HexColor = new("^#[0-9a-fA-F]{6}$", RegexOptions.Compiled);

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IFileStorage _storage;

    public SiteBrandingService(IApplicationDbContext db, ICurrentUser user, IFileStorage storage)
    {
        _db = db;
        _user = user;
        _storage = storage;
    }

    public async Task<SiteBrandingDto> GetPublicAsync(string? code, string? host, CancellationToken ct = default)
    {
        var sites = _db.Sites.AsNoTracking().Where(s => s.Status == Domain.Enums.SiteStatus.Active && !s.IsDeleted);

        Site? site = null;
        if (!string.IsNullOrWhiteSpace(code))
        {
            var normalized = code.Trim().ToLowerInvariant();
            site = await sites.FirstOrDefaultAsync(s => s.Code.ToLower() == normalized, ct);
        }

        if (site is null && !string.IsNullOrWhiteSpace(host))
        {
            var hostName = host.Split(':')[0].Split('.')[0];
            if (!new[] { "www", "api", "admin", "portal", "localhost" }.Contains(hostName))
            {
                var normalized = hostName.ToLowerInvariant();
                site = await sites.FirstOrDefaultAsync(s => s.Code.ToLower() == normalized, ct);
            }
        }

        site ??= await sites.OrderBy(s => s.SiteId).FirstOrDefaultAsync(ct)
                 ?? throw AppException.NotFound("Aktif site bulunamadı.");

        var branding = await _db.SiteBrandings.AsNoTracking().FirstOrDefaultAsync(b => b.SiteId == site.SiteId, ct)
                        ?? new SiteBranding { SiteId = site.SiteId };
        return await MapAsync(site, branding, ct);
    }

    public async Task<IReadOnlyList<PublicSiteSummaryDto>> GetPublicSitesAsync(CancellationToken ct = default)
    {
        var sites = await _db.Sites.AsNoTracking()
            .Where(s => s.Status == Domain.Enums.SiteStatus.Active && !s.IsDeleted)
            .OrderBy(s => s.Name).ToListAsync(ct);
        var brandings = await _db.SiteBrandings.AsNoTracking().ToListAsync(ct);

        return sites.Select(site =>
        {
            var branding = brandings.FirstOrDefault(b => b.SiteId == site.SiteId);
            return new PublicSiteSummaryDto(site.Code, site.Name, site.City, site.District,
                BrandingUrl(site.SiteId, "logo", branding?.LogoPath, branding?.UpdatedDate ?? branding?.CreatedDate));
        }).ToList();
    }

    public async Task<SiteBrandingDto> GetAdminAsync(CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var site = await _db.Sites.AsNoTracking().FirstOrDefaultAsync(s => s.SiteId == siteId, ct)
                   ?? throw AppException.NotFound("Site bulunamadı.");
        var branding = await EnsureBrandingAsync(siteId, ct);
        return await MapAsync(site, branding, ct);
    }

    public async Task<SiteBrandingDto> UpdateAsync(UpdateSiteBrandingRequest r, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var site = await _db.Sites.FirstOrDefaultAsync(s => s.SiteId == siteId, ct)
                   ?? throw AppException.NotFound("Site bulunamadı.");
        var branding = await EnsureBrandingAsync(siteId, ct);

        branding.PrimaryColor = NormalizeColor(r.PrimaryColor, "#0f766e");
        branding.AccentColor = NormalizeColor(r.AccentColor, "#14b8a6");
        branding.Tagline = Limit(r.Tagline, 250);
        branding.LoginTitle = Limit(r.LoginTitle, 300);
        branding.LoginSubtitle = Limit(r.LoginSubtitle, 500);
        branding.WelcomeText = Limit(r.WelcomeText, 500);
        branding.SupportEmail = Limit(r.SupportEmail, 254);
        branding.SupportPhone = Limit(r.SupportPhone, 30);
        branding.Address = Limit(r.Address, 500);
        branding.WebsiteUrl = Limit(r.WebsiteUrl, 300);
        branding.UpdatedDate = DateTime.UtcNow;
        branding.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);

        return await MapAsync(site, branding, ct);
    }

    public async Task<SiteBrandingDto> UploadImageAsync(string kind, Stream stream, string fileName, string contentType,
        long size, CancellationToken ct = default)
    {
        if (kind is not ("logo" or "hero"))
            throw new AppException("Geçersiz görsel türü.");
        if (size <= 0) throw new AppException("Dosya içeriği boş.");
        if (size > 5 * 1024 * 1024) throw new AppException("Görsel boyutu 5 MB'ı aşamaz.");
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext)) throw new AppException("Yalnızca PNG, JPG, WEBP veya SVG yüklenebilir.");
        if (!contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) && ext != ".svg")
            throw new AppException("Dosya bir görsel olmalıdır.");

        var siteId = Scope.SiteId(null, _user);
        var site = await _db.Sites.AsNoTracking().FirstOrDefaultAsync(s => s.SiteId == siteId, ct)
                   ?? throw AppException.NotFound("Site bulunamadı.");
        var branding = await EnsureBrandingAsync(siteId, ct);

        var stored = await _storage.SaveAsync(stream, fileName, contentType, ct);
        var oldPath = kind == "logo" ? branding.LogoPath : branding.HeroImagePath;

        if (kind == "logo")
        {
            branding.LogoPath = stored;
            branding.LogoContentType = contentType;
        }
        else
        {
            branding.HeroImagePath = stored;
            branding.HeroImageContentType = contentType;
        }
        branding.UpdatedDate = DateTime.UtcNow;
        branding.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);

        if (!string.IsNullOrWhiteSpace(oldPath) && oldPath != stored)
        {
            try { _storage.Delete(oldPath); } catch { /* eski dosya yoksa yoksay */ }
        }

        return await MapAsync(site, branding, ct);
    }

    public async Task<SiteBrandingDto> DeleteImageAsync(string kind, CancellationToken ct = default)
    {
        if (kind is not ("logo" or "hero")) throw new AppException("Geçersiz görsel türü.");
        var siteId = Scope.SiteId(null, _user);
        var site = await _db.Sites.AsNoTracking().FirstOrDefaultAsync(s => s.SiteId == siteId, ct)
                   ?? throw AppException.NotFound("Site bulunamadı.");
        var branding = await EnsureBrandingAsync(siteId, ct);
        var oldPath = kind == "logo" ? branding.LogoPath : branding.HeroImagePath;

        if (kind == "logo")
        {
            branding.LogoPath = null;
            branding.LogoContentType = null;
        }
        else
        {
            branding.HeroImagePath = null;
            branding.HeroImageContentType = null;
        }
        branding.UpdatedDate = DateTime.UtcNow;
        branding.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);

        if (!string.IsNullOrWhiteSpace(oldPath))
        {
            try { _storage.Delete(oldPath); } catch { /* yoksay */ }
        }
        return await MapAsync(site, branding, ct);
    }

    public async Task<BrandingImageResult> GetImageAsync(long siteId, string kind, CancellationToken ct = default)
    {
        if (kind is not ("logo" or "hero")) throw new AppException("Geçersiz görsel türü.");
        var branding = await _db.SiteBrandings.AsNoTracking().FirstOrDefaultAsync(b => b.SiteId == siteId, ct)
                       ?? throw AppException.NotFound("Marka kaydı bulunamadı.");
        var path = kind == "logo" ? branding.LogoPath : branding.HeroImagePath;
        var contentType = kind == "logo" ? branding.LogoContentType : branding.HeroImageContentType;
        if (string.IsNullOrWhiteSpace(path)) throw AppException.NotFound("Görsel yüklenmemiş.");

        var stream = _storage.OpenRead(path);
        var fileName = $"site-{siteId}-{kind}{Path.GetExtension(path)}";
        return new BrandingImageResult(stream, contentType ?? "image/png", fileName);
    }

    private async Task<SiteBrandingDto> MapAsync(Site site, SiteBranding branding, CancellationToken ct)
    {
        var villaCount = await _db.Villas.CountAsync(v => v.SiteId == site.SiteId && !v.IsDeleted, ct);
        var blockCount = await _db.Blocks.CountAsync(b => b.SiteId == site.SiteId && !b.IsDeleted, ct);
        return new SiteBrandingDto(site.SiteId, site.Code, site.Name, site.City, site.District,
            branding.PrimaryColor, branding.AccentColor, branding.Tagline, branding.LoginTitle,
            branding.LoginSubtitle, branding.WelcomeText, branding.SupportEmail, branding.SupportPhone,
            branding.Address, branding.WebsiteUrl,
            BrandingUrl(site.SiteId, "logo", branding.LogoPath, branding.UpdatedDate ?? branding.CreatedDate),
            BrandingUrl(site.SiteId, "hero", branding.HeroImagePath, branding.UpdatedDate ?? branding.CreatedDate),
            villaCount, blockCount, branding.UpdatedDate ?? branding.CreatedDate);
    }

    private static string? BrandingUrl(long siteId, string kind, string? path, DateTime? version)
        => string.IsNullOrWhiteSpace(path)
            ? null
            : $"/api/v1/public/site-branding/{siteId}/{kind}?v={version?.Ticks ?? 0}";

    private async Task<SiteBranding> EnsureBrandingAsync(long siteId, CancellationToken ct)
    {
        var branding = await _db.SiteBrandings.FirstOrDefaultAsync(b => b.SiteId == siteId, ct);
        if (branding is not null) return branding;

        branding = new SiteBranding
        {
            SiteId = siteId,
            PrimaryColor = "#0f766e",
            AccentColor = "#14b8a6",
            Tagline = "From Vision to Delivery",
            LoginTitle = "Site yönetiminin tüm süreçleri tek platformda",
            LoginSubtitle = "Operasyon, finans ve iletişim süreçleri için rol bazlı, denetlenebilir bir yönetim deneyimi.",
            WelcomeText = "Devam etmek için kurumsal hesabınızı kullanın.",
            CreatedUserId = _user.UserId
        };
        _db.SiteBrandings.Add(branding);
        await _db.SaveChangesAsync(ct);
        return branding;
    }

    private static string NormalizeColor(string? value, string fallback)
        => !string.IsNullOrWhiteSpace(value) && HexColor.IsMatch(value) ? value : fallback;

    private static string? Limit(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length > max ? trimmed[..max] : trimmed;
    }
}
