using Microsoft.AspNetCore.Mvc;
using VillaSite360.Api.Auth;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.Accounts;
using VillaSite360.Application.Features.Collections;
using VillaSite360.Application.Features.Dues;

namespace VillaSite360.Api.Controllers;

[ApiController]
[Route("api/v1/accounts")]
public class AccountsController : ControllerBase
{
    private readonly IAccountService _service;
    public AccountsController(IAccountService service) => _service = service;

    [HttpGet("{accountId:long}/statement")]
    [HasPermission(PermissionCatalog.AccountsRead)]
    public async Task<StatementDto> Statement(long accountId, [FromQuery] DateTime? start, [FromQuery] DateTime? end, CancellationToken ct)
        => await _service.GetAccountStatementAsync(accountId, start, end, ct);

    [HttpGet("transaction-types")]
    [HasPermission(PermissionCatalog.AccountsRead)]
    public async Task<object> TransactionTypes(CancellationToken ct)
        => (await _service.GetTransactionTypesAsync(ct)).Select(t => new { t.TransactionTypeId, t.Code, t.Name, Direction = t.Direction.ToString() });

    [HttpPost("transactions")]
    [HasPermission(PermissionCatalog.FinanceWrite)]
    public async Task<StatementLineDto> CreateTransaction([FromBody] CreateManualTransactionRequest request, CancellationToken ct)
        => await _service.CreateManualTransactionAsync(request, ct);
}

[ApiController]
[Route("api/v1/dues")]
public class DuesController : ControllerBase
{
    private readonly IDueService _service;
    public DuesController(IDueService service) => _service = service;

    [HttpGet]
    [HasPermission(PermissionCatalog.DuesRead)]
    public async Task<PagedResult<DueListItemDto>> List([FromQuery] DueFilter filter, CancellationToken ct)
        => await _service.GetDuesAsync(filter, ct);

    [HttpPost]
    [HasPermission(PermissionCatalog.DuesWrite)]
    public async Task<DueListItemDto> Create([FromBody] CreateManualDueRequest request, CancellationToken ct)
        => await _service.CreateManualDueAsync(request, ct);

    [HttpPost("apply-interest")]
    [HasPermission(PermissionCatalog.DuesWrite)]
    public async Task<ApplyInterestResultDto> ApplyInterest([FromQuery] long? siteId, CancellationToken ct)
        => await _service.ApplyInterestAsync(siteId, ct);
}

[ApiController]
[Route("api/v1/due-definitions")]
public class DueDefinitionsController : ControllerBase
{
    private readonly IDueService _service;
    public DueDefinitionsController(IDueService service) => _service = service;

    [HttpGet]
    [HasPermission(PermissionCatalog.DuesRead)]
    public async Task<IReadOnlyList<DueDefinitionDto>> List([FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetDefinitionsAsync(siteId, ct);

    [HttpPost]
    [HasPermission(PermissionCatalog.DuesWrite)]
    public async Task<DueDefinitionDto> Create([FromBody] CreateDueDefinitionRequest request, CancellationToken ct)
        => await _service.CreateDefinitionAsync(request, ct);

    [HttpPut("{id:long}")]
    [HasPermission(PermissionCatalog.DuesWrite)]
    public async Task<DueDefinitionDto> Update(long id, [FromBody] CreateDueDefinitionRequest request, CancellationToken ct)
        => await _service.UpdateDefinitionAsync(id, request, ct);

    [HttpDelete("{id:long}")]
    [HasPermission(PermissionCatalog.DuesWrite)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await _service.DeleteDefinitionAsync(id, ct);
        return NoContent();
    }

    [HttpGet("{id:long}/preview")]
    [HasPermission(PermissionCatalog.DuesRead)]
    public async Task<DuePreviewDto> Preview(long id, CancellationToken ct) => await _service.PreviewAsync(id, ct);

    [HttpPost("{id:long}/generate")]
    [HasPermission(PermissionCatalog.DuesWrite)]
    public async Task<GenerateDuesResultDto> Generate(long id, [FromBody] GenerateDuesRequest? request, CancellationToken ct)
        => await _service.GenerateAsync(request is null ? new GenerateDuesRequest(id) : request with { DueDefinitionId = id }, ct);
}

[ApiController]
[Route("api/v1/collections")]
public class CollectionsController : ControllerBase
{
    private readonly ICollectionService _service;
    public CollectionsController(ICollectionService service) => _service = service;

    [HttpGet]
    [HasPermission(PermissionCatalog.CollectionsRead)]
    public async Task<PagedResult<CollectionListItemDto>> List([FromQuery] CollectionFilter filter, CancellationToken ct)
        => await _service.GetListAsync(filter, ct);

    [HttpGet("{id:long}")]
    [HasPermission(PermissionCatalog.CollectionsRead)]
    public async Task<CollectionDetailDto> Get(long id, CancellationToken ct) => await _service.GetAsync(id, ct);

    [HttpPost]
    [HasPermission(PermissionCatalog.CollectionsWrite)]
    public async Task<ActionResult<CollectionDetailDto>> Create([FromBody] CreateCollectionRequest request, CancellationToken ct)
    {
        var idempotencyKey = Request.Headers["Idempotency-Key"].ToString();
        if (!string.IsNullOrWhiteSpace(idempotencyKey)) request = request with { IdempotencyKey = idempotencyKey };
        var result = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = result.CollectionId }, result);
    }

    [HttpPost("{id:long}/cancel")]
    [HasPermission(PermissionCatalog.CollectionsWrite)]
    public async Task<CollectionDetailDto> Cancel(long id, [FromBody] CancelCollectionRequest request, CancellationToken ct)
        => await _service.CancelAsync(id, request, ct);
}
