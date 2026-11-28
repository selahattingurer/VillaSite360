using Microsoft.AspNetCore.Mvc;
using VillaSite360.Api.Auth;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.Residents;

namespace VillaSite360.Api.Controllers;

[ApiController]
[Route("api/v1/owners")]
public class OwnersController : ControllerBase
{
    private readonly IResidentService _service;
    public OwnersController(IResidentService service) => _service = service;

    [HttpGet]
    [HasPermission(PermissionCatalog.OwnersRead)]
    public async Task<PagedResult<OwnerListItemDto>> List([FromQuery] ResidentFilter filter, CancellationToken ct)
        => await _service.GetOwnersAsync(filter, ct);

    [HttpGet("{id:long}")]
    [HasPermission(PermissionCatalog.OwnersRead)]
    public async Task<OwnerDetailDto> Get(long id, CancellationToken ct) => await _service.GetOwnerAsync(id, ct);

    [HttpPost]
    [HasPermission(PermissionCatalog.OwnersWrite)]
    public async Task<ActionResult<OwnerDetailDto>> Create([FromBody] UpsertOwnerRequest request, CancellationToken ct)
    {
        var result = await _service.CreateOwnerAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = result.OwnerId }, result);
    }

    [HttpPut("{id:long}")]
    [HasPermission(PermissionCatalog.OwnersWrite)]
    public async Task<OwnerDetailDto> Update(long id, [FromBody] UpsertOwnerRequest request, CancellationToken ct)
        => await _service.UpdateOwnerAsync(id, request, ct);

    [HttpDelete("{id:long}")]
    [HasPermission(PermissionCatalog.OwnersWrite)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await _service.DeleteOwnerAsync(id, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/tenants")]
public class TenantsController : ControllerBase
{
    private readonly IResidentService _service;
    public TenantsController(IResidentService service) => _service = service;

    [HttpGet]
    [HasPermission(PermissionCatalog.TenantsRead)]
    public async Task<PagedResult<TenantListItemDto>> List([FromQuery] ResidentFilter filter, CancellationToken ct)
        => await _service.GetTenantsAsync(filter, ct);

    [HttpGet("{id:long}")]
    [HasPermission(PermissionCatalog.TenantsRead)]
    public async Task<TenantDetailDto> Get(long id, CancellationToken ct) => await _service.GetTenantAsync(id, ct);

    [HttpPost]
    [HasPermission(PermissionCatalog.TenantsWrite)]
    public async Task<ActionResult<TenantDetailDto>> Create([FromBody] UpsertTenantRequest request, CancellationToken ct)
    {
        var result = await _service.CreateTenantAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = result.TenantId }, result);
    }

    [HttpPut("{id:long}")]
    [HasPermission(PermissionCatalog.TenantsWrite)]
    public async Task<TenantDetailDto> Update(long id, [FromBody] UpsertTenantRequest request, CancellationToken ct)
        => await _service.UpdateTenantAsync(id, request, ct);

    [HttpDelete("{id:long}")]
    [HasPermission(PermissionCatalog.TenantsWrite)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await _service.DeleteTenantAsync(id, ct);
        return NoContent();
    }
}
