using Microsoft.AspNetCore.Mvc;
using VillaSite360.Api.Auth;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.SiteMap;

namespace VillaSite360.Api.Controllers;

[ApiController]
[Route("api/v1/site-map")]
public class SiteMapController : ControllerBase
{
    private readonly ISiteMapService _service;
    private readonly ISiteMapDesignerService _designer;
    public SiteMapController(ISiteMapService service, ISiteMapDesignerService designer)
    {
        _service = service;
        _designer = designer;
    }

    [HttpGet]
    [HasPermission(PermissionCatalog.VillasRead)]
    public async Task<SiteMapDto> Get([FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetAsync(siteId, ct);

    [HttpPost("rows")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<SiteMapRowDto> CreateRow([FromBody] CreateSiteMapRowRequest request, CancellationToken ct)
        => await _service.CreateRowAsync(request, ct);

    [HttpPut("rows/{id:long}")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<SiteMapRowDto> UpdateRow(long id, [FromBody] UpdateSiteMapRowRequest request, CancellationToken ct)
        => await _service.UpdateRowAsync(id, request, ct);

    [HttpPut("rows/{id:long}/position")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<SiteMapRowDto> MoveRow(long id, [FromBody] MoveSiteMapRowRequest request, CancellationToken ct)
        => await _service.MoveRowAsync(id, request, ct);

    [HttpDelete("rows/{id:long}")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<IActionResult> DeleteRow(long id, CancellationToken ct)
    {
        await _service.DeleteRowAsync(id, ct);
        return NoContent();
    }

    [HttpPost("units/{id:long}/assign")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<SiteMapUnitDto> Assign(long id, [FromBody] AssignSiteMapUnitRequest request, CancellationToken ct)
        => await _service.AssignUnitAsync(id, request, ct);

    [HttpPost("units/{id:long}/unassign")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<SiteMapUnitDto> Unassign(long id, CancellationToken ct)
        => await _service.UnassignUnitAsync(id, ct);

    [HttpPost("rows/{id:long}/swap")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<SiteMapDto> SwapRows(long id, [FromBody] SwapSiteMapRowsRequest request, CancellationToken ct)
        => await _service.SwapRowsAsync(id, request.OtherRowId, ct);

    [HttpPost("auto-layout")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<SiteMapDto> AutoLayout([FromBody] AutoLayoutRequest? request, CancellationToken ct)
        => await _service.AutoLayoutAsync(request ?? new AutoLayoutRequest(), ct);

    [HttpPut("plan")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<SiteMapPlanDto> UpdatePlan([FromBody] UpdateSiteMapPlanRequest request, CancellationToken ct)
        => await _service.UpdatePlanAsync(request, ct);

    // ---------- Parametrik yerleşim + ortak alanlar ----------
    [HttpPost("generate")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<SiteMapDto> Generate([FromBody] GenerateSiteLayoutRequest request, CancellationToken ct)
        => await _designer.GenerateLayoutAsync(request, ct);

    [HttpPost("objects")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<SitePlanObjectDto> CreateObject([FromBody] SitePlanObjectRequest request, CancellationToken ct)
        => await _designer.CreateObjectAsync(request, ct);

    [HttpPut("objects/{id:long}")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<SitePlanObjectDto> UpdateObject(long id, [FromBody] SitePlanObjectRequest request, CancellationToken ct)
        => await _designer.UpdateObjectAsync(id, request, ct);

    [HttpPut("objects/{id:long}/position")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<SitePlanObjectDto> MoveObject(long id, [FromBody] MoveSitePlanObjectRequest request, CancellationToken ct)
        => await _designer.MoveObjectAsync(id, request, ct);

    [HttpDelete("objects/{id:long}")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<IActionResult> DeleteObject(long id, CancellationToken ct)
    {
        await _designer.DeleteObjectAsync(id, ct);
        return NoContent();
    }
}
