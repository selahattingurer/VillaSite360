using Microsoft.AspNetCore.Mvc;
using VillaSite360.Api.Auth;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.Accounts;
using VillaSite360.Application.Features.Collections;
using VillaSite360.Application.Features.Dues;
using VillaSite360.Application.Features.Residents;
using VillaSite360.Application.Features.Villas;

namespace VillaSite360.Api.Controllers;

[ApiController]
[Route("api/v1/villas")]
public class VillasController : ControllerBase
{
    private readonly IVillaService _villas;
    public VillasController(IVillaService villas) => _villas = villas;

    [HttpGet]
    [HasPermission(PermissionCatalog.VillasRead)]
    public async Task<PagedResult<VillaListItemDto>> List([FromQuery] VillaFilter filter, CancellationToken ct)
        => await _villas.GetListAsync(filter, ct);

    [HttpGet("lookup")]
    [HasPermission(PermissionCatalog.VillasRead)]
    public async Task<IReadOnlyList<VillaLookupDto>> Lookup([FromQuery] string? search, CancellationToken ct)
        => await _villas.LookupAsync(search, ct);

    [HttpGet("blocks")]
    [HasPermission(PermissionCatalog.VillasRead)]
    public async Task<IReadOnlyList<BlockDto>> Blocks([FromQuery] long? siteId, CancellationToken ct)
        => await _villas.GetBlocksAsync(siteId, ct);

    [HttpGet("{id:long}")]
    [HasPermission(PermissionCatalog.VillasRead)]
    public async Task<VillaDetailDto> Get(long id, CancellationToken ct) => await _villas.GetAsync(id, ct);

    [HttpPost]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<ActionResult<VillaDetailDto>> Create([FromBody] CreateVillaRequest request, CancellationToken ct)
    {
        var result = await _villas.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = result.VillaId }, result);
    }

    [HttpPut("{id:long}")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<VillaDetailDto> Update(long id, [FromBody] UpdateVillaRequest request, CancellationToken ct)
        => await _villas.UpdateAsync(id, request, ct);

    [HttpDelete("{id:long}")]
    [HasPermission(PermissionCatalog.VillasWrite)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await _villas.DeleteAsync(id, ct);
        return NoContent();
    }

    // ---- Cari ----
    [HttpGet("{id:long}/accounts")]
    [HasPermission(PermissionCatalog.AccountsRead)]
    public async Task<IReadOnlyList<AccountSummaryDto>> Accounts(long id, [FromServices] IAccountService service, CancellationToken ct)
        => await service.GetVillaAccountsAsync(id, ct);

    [HttpGet("{id:long}/statement")]
    [HasPermission(PermissionCatalog.AccountsRead)]
    public async Task<StatementDto> Statement(long id, [FromQuery] DateTime? start, [FromQuery] DateTime? end,
        [FromServices] IAccountService service, CancellationToken ct)
        => await service.GetVillaStatementAsync(id, start, end, ct);

    [HttpGet("{id:long}/dues")]
    [HasPermission(PermissionCatalog.DuesRead)]
    public async Task<IReadOnlyList<DueListItemDto>> Dues(long id, [FromQuery] bool onlyOpen, [FromServices] IDueService service, CancellationToken ct)
        => await service.GetVillaDuesAsync(id, onlyOpen, ct);

    // ---- Malik / kiracı ilişkileri ----
    [HttpPost("{id:long}/owners")]
    [HasPermission(PermissionCatalog.OwnersWrite)]
    public async Task<IActionResult> AssignOwner(long id, [FromBody] AssignOwnerRequest request,
        [FromServices] IResidentService service, CancellationToken ct)
    {
        await service.AssignOwnerAsync(id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:long}/owners/{villaOwnerId:long}")]
    [HasPermission(PermissionCatalog.OwnersWrite)]
    public async Task<IActionResult> EndOwner(long id, long villaOwnerId, [FromQuery] DateTime? endDate,
        [FromServices] IResidentService service, CancellationToken ct)
    {
        await service.EndOwnerAsync(villaOwnerId, new EndRelationRequest(endDate), ct);
        return NoContent();
    }

    [HttpPost("{id:long}/tenants")]
    [HasPermission(PermissionCatalog.TenantsWrite)]
    public async Task<IActionResult> AssignTenant(long id, [FromBody] AssignTenantRequest request,
        [FromServices] IResidentService service, CancellationToken ct)
    {
        await service.AssignTenantAsync(id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:long}/tenants/{villaTenantId:long}")]
    [HasPermission(PermissionCatalog.TenantsWrite)]
    public async Task<IActionResult> EndTenant(long id, long villaTenantId, [FromQuery] DateTime? endDate,
        [FromServices] IResidentService service, CancellationToken ct)
    {
        await service.EndTenantAsync(villaTenantId, new EndRelationRequest(endDate), ct);
        return NoContent();
    }
}
