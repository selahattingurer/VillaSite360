using Microsoft.AspNetCore.Mvc;
using VillaSite360.Api.Auth;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.Assets;
using VillaSite360.Application.Features.Communications;
using VillaSite360.Application.Features.Tickets;

namespace VillaSite360.Api.Controllers;

[ApiController]
[Route("api/v1/assets")]
public class AssetsController : ControllerBase
{
    private readonly IAssetService _service;
    public AssetsController(IAssetService service) => _service = service;

    [HttpGet("categories")]
    [HasPermission(PermissionCatalog.AssetsRead)]
    public async Task<IReadOnlyList<AssetCategoryDto>> Categories([FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetCategoriesAsync(siteId, ct);

    [HttpGet]
    [HasPermission(PermissionCatalog.AssetsRead)]
    public async Task<PagedResult<AssetListItemDto>> List([FromQuery] AssetFilter filter, CancellationToken ct)
        => await _service.GetAssetsAsync(filter, ct);

    [HttpGet("{id:long}")]
    [HasPermission(PermissionCatalog.AssetsRead)]
    public async Task<AssetDetailDto> Get(long id, CancellationToken ct) => await _service.GetAssetAsync(id, ct);

    [HttpPost]
    [HasPermission(PermissionCatalog.AssetsWrite)]
    public async Task<AssetDetailDto> Create([FromBody] UpsertAssetRequest request, CancellationToken ct)
        => await _service.CreateAssetAsync(request, ct);

    [HttpPut("{id:long}")]
    [HasPermission(PermissionCatalog.AssetsWrite)]
    public async Task<AssetDetailDto> Update(long id, [FromBody] UpsertAssetRequest request, CancellationToken ct)
        => await _service.UpdateAssetAsync(id, request, ct);

    [HttpDelete("{id:long}")]
    [HasPermission(PermissionCatalog.AssetsWrite)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await _service.DeleteAssetAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:long}/assign")]
    [HasPermission(PermissionCatalog.AssetsWrite)]
    public async Task<IActionResult> Assign(long id, [FromBody] AssignAssetRequest request, CancellationToken ct)
    {
        await _service.AssignAssetAsync(id, request, ct);
        return NoContent();
    }

    [HttpGet("maintenance-plans")]
    [HasPermission(PermissionCatalog.AssetsRead)]
    public async Task<IReadOnlyList<MaintenancePlanDto>> Plans([FromQuery] bool? onlyDue, CancellationToken ct)
        => await _service.GetMaintenancePlansAsync(onlyDue, ct);

    [HttpPost("maintenance-plans")]
    [HasPermission(PermissionCatalog.AssetsWrite)]
    public async Task<MaintenancePlanDto> CreatePlan([FromBody] CreateMaintenancePlanRequest request, CancellationToken ct)
        => await _service.CreateMaintenancePlanAsync(request, ct);

    [HttpGet("maintenance-records")]
    [HasPermission(PermissionCatalog.AssetsRead)]
    public async Task<IReadOnlyList<MaintenanceRecordDto>> Records([FromQuery] long? assetId, CancellationToken ct)
        => await _service.GetMaintenanceRecordsAsync(assetId, ct);

    [HttpPost("maintenance-records")]
    [HasPermission(PermissionCatalog.AssetsWrite)]
    public async Task<MaintenanceRecordDto> CreateRecord([FromBody] CreateMaintenanceRecordRequest request, CancellationToken ct)
        => await _service.CreateMaintenanceRecordAsync(request, ct);
}

[ApiController]
[Route("api/v1/tickets")]
public class TicketsController : ControllerBase
{
    private readonly ITicketService _service;
    public TicketsController(ITicketService service) => _service = service;

    [HttpGet("categories")]
    [HasPermission(PermissionCatalog.TicketsRead)]
    public async Task<IReadOnlyList<TicketCategoryDto>> Categories([FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetCategoriesAsync(siteId, ct);

    [HttpGet("stats")]
    [HasPermission(PermissionCatalog.TicketsRead)]
    public async Task<TicketStatsDto> Stats([FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetStatsAsync(siteId, ct);

    [HttpGet]
    [HasPermission(PermissionCatalog.TicketsRead)]
    public async Task<PagedResult<TicketListItemDto>> List([FromQuery] TicketFilter filter, CancellationToken ct)
        => await _service.GetListAsync(filter, ct);

    [HttpGet("{id:long}")]
    [HasPermission(PermissionCatalog.TicketsRead)]
    public async Task<TicketDetailDto> Get(long id, CancellationToken ct) => await _service.GetAsync(id, ct);

    [HttpPost]
    [HasPermission(PermissionCatalog.TicketsWrite)]
    public async Task<TicketDetailDto> Create([FromBody] CreateTicketRequest request, CancellationToken ct)
        => await _service.CreateAsync(request, ct);

    [HttpPost("{id:long}/assign")]
    [HasPermission(PermissionCatalog.TicketsWrite)]
    public async Task<TicketDetailDto> Assign(long id, [FromBody] AssignTicketRequest request, CancellationToken ct)
        => await _service.AssignAsync(id, request, ct);

    [HttpPost("{id:long}/status")]
    [HasPermission(PermissionCatalog.TicketsWrite)]
    public async Task<TicketDetailDto> ChangeStatus(long id, [FromBody] ChangeTicketStatusRequest request, CancellationToken ct)
        => await _service.ChangeStatusAsync(id, request, ct);

    [HttpPost("{id:long}/rate")]
    [HasPermission(PermissionCatalog.TicketsWrite)]
    public async Task<TicketDetailDto> Rate(long id, [FromBody] RateTicketRequest request, CancellationToken ct)
        => await _service.RateAsync(id, request, ct);
}

[ApiController]
[Route("api/v1/announcements")]
public class AnnouncementsController : ControllerBase
{
    private readonly IAnnouncementService _service;
    public AnnouncementsController(IAnnouncementService service) => _service = service;

    [HttpGet]
    [HasPermission(PermissionCatalog.AnnouncementsRead)]
    public async Task<PagedResult<AnnouncementListItemDto>> List([FromQuery] AnnouncementFilter filter, CancellationToken ct)
        => await _service.GetListAsync(filter, ct);

    [HttpGet("portal")]
    [HasPermission(PermissionCatalog.PortalAccess)]
    public async Task<IReadOnlyList<AnnouncementListItemDto>> Portal(CancellationToken ct)
        => await _service.GetPortalAnnouncementsAsync(ct);

    [HttpGet("{id:long}")]
    [HasPermission(PermissionCatalog.AnnouncementsRead)]
    public async Task<AnnouncementDetailDto> Get(long id, CancellationToken ct) => await _service.GetAsync(id, ct);

    [HttpPost]
    [HasPermission(PermissionCatalog.AnnouncementsWrite)]
    public async Task<AnnouncementDetailDto> Create([FromBody] CreateAnnouncementRequest request, CancellationToken ct)
        => await _service.CreateAsync(request, ct);

    [HttpPut("{id:long}")]
    [HasPermission(PermissionCatalog.AnnouncementsWrite)]
    public async Task<AnnouncementDetailDto> Update(long id, [FromBody] CreateAnnouncementRequest request, CancellationToken ct)
        => await _service.UpdateAsync(id, request, ct);

    [HttpDelete("{id:long}")]
    [HasPermission(PermissionCatalog.AnnouncementsWrite)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:long}/read")]
    [HasPermission(PermissionCatalog.AnnouncementsRead)]
    public async Task<IActionResult> MarkRead(long id, CancellationToken ct)
    {
        await _service.MarkReadAsync(id, ct);
        return NoContent();
    }
}
