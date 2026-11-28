using Microsoft.AspNetCore.Mvc;
using VillaSite360.Api.Auth;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.Integrations;

namespace VillaSite360.Api.Controllers;

[ApiController]
[Route("api/v1/integrations")]
public class IntegrationsController : ControllerBase
{
    private readonly IExternalDataService _service;
    public IntegrationsController(IExternalDataService service) => _service = service;

    /// <summary>Dashboard için döviz kurları, 5 günlük hava durumu ve güncel haberler.</summary>
    [HttpGet("dashboard-pulse")]
    [HasPermission(PermissionCatalog.DashboardView)]
    public async Task<DashboardPulseDto> DashboardPulse([FromQuery] long? siteId, [FromQuery] bool force,
        CancellationToken ct)
        => await _service.GetDashboardPulseAsync(siteId, force, ct);
}
