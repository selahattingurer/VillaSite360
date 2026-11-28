using VillaSite360.Domain.Common;

namespace VillaSite360.Domain.Entities;

/// <summary>Site bazlı marka ve giriş ekranı görünümü.</summary>
public class SiteBranding : BaseEntity, ISiteScoped
{
    public long SiteBrandingId { get; set; }
    public long SiteId { get; set; }
    public string PrimaryColor { get; set; } = "#0f766e";
    public string AccentColor { get; set; } = "#14b8a6";
    public string? Tagline { get; set; }
    public string? LoginTitle { get; set; }
    public string? LoginSubtitle { get; set; }
    public string? WelcomeText { get; set; }
    public string? SupportEmail { get; set; }
    public string? SupportPhone { get; set; }
    public string? Address { get; set; }
    public string? WebsiteUrl { get; set; }
    public string? LogoPath { get; set; }
    public string? LogoContentType { get; set; }
    public string? HeroImagePath { get; set; }
    public string? HeroImageContentType { get; set; }

    public Site? Site { get; set; }
}
