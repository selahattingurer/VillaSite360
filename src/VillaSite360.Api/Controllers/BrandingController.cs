using VillaSite360.Api.Auth;
using VillaSite360.Application.Features.Integrations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VillaSite360.Application.Features.Branding;

namespace VillaSite360.Api.Controllers;

[ApiController]
[Route("api/v1/public")]
[AllowAnonymous]
public class PublicBrandingController : ControllerBase
{
    private readonly ISiteBrandingService _service;
    public PublicBrandingController(ISiteBrandingService service) => _service = service;

    /// <summary>Giriş ekranı için site markası. Kod verilmezse varsayılan aktif site döner.</summary>
    [HttpGet("site-branding")]
    public async Task<SiteBrandingDto> Get([FromQuery] string? code, [FromQuery] string? host, CancellationToken ct)
        => await _service.GetPublicAsync(code, host ?? Request.Host.Value, ct);

    /// <summary>Giriş ekranındaki site seçici için aktif siteler.</summary>
    [HttpGet("sites")]
    public async Task<IReadOnlyList<PublicSiteSummaryDto>> Sites(CancellationToken ct)
        => await _service.GetPublicSitesAsync(ct);

    /// <summary>İl/ilçe veya adres araması ile koordinat bulma (giriş öncesi).</summary>
    [HttpGet("geocode")]
    public async Task<GeoLookupDto?> Geocode([FromQuery] string query,
        [FromServices] VillaSite360.Application.Features.Integrations.IExternalDataService external, CancellationToken ct)
        => await external.GeocodeQueryAsync(query, ct);

    /// <summary>Site logosu veya kapak görseli (giriş öncesi erişilebilir).</summary>
    [HttpGet("site-branding/{siteId:long}/{kind}")]
    public async Task<IActionResult> Image(long siteId, string kind, CancellationToken ct)
    {
        var image = await _service.GetImageAsync(siteId, kind, ct);
        Response.Headers.CacheControl = "public,max-age=3600";
        return File(image.Stream, image.ContentType, image.FileName);
    }
}

[ApiController]
[Route("api/v1/settings/branding")]
public class SiteBrandingSettingsController : ControllerBase
{
    private readonly ISiteBrandingService _service;
    public SiteBrandingSettingsController(ISiteBrandingService service) => _service = service;

    [HttpGet]
    [HasPermission(Application.Common.PermissionCatalog.SettingsManage)]
    public async Task<SiteBrandingDto> Get(CancellationToken ct) => await _service.GetAdminAsync(ct);

    [HttpPut]
    [HasPermission(Application.Common.PermissionCatalog.SettingsManage)]
    public async Task<SiteBrandingDto> Update([FromBody] UpdateSiteBrandingRequest request, CancellationToken ct)
        => await _service.UpdateAsync(request, ct);

    [HttpPost("{kind}/upload")]
    [HasPermission(Application.Common.PermissionCatalog.SettingsManage)]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<SiteBrandingDto> Upload(string kind, [FromForm] IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return await _service.UploadImageAsync(kind, stream, file.FileName, file.ContentType, file.Length, ct);
    }

    [HttpDelete("{kind}")]
    [HasPermission(Application.Common.PermissionCatalog.SettingsManage)]
    public async Task<SiteBrandingDto> Delete(string kind, CancellationToken ct)
        => await _service.DeleteImageAsync(kind, ct);
}
