using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using VillaSite360.Api.Auth;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.Documents;
using VillaSite360.Application.Features.Reports;
using VillaSite360.Application.Features.Settings;

namespace VillaSite360.Api.Controllers;

[ApiController]
[Route("api/v1/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _service;
    public ReportsController(IReportService service) => _service = service;

    [HttpGet("debtors")]
    [HasPermission(PermissionCatalog.ReportsView)]
    public async Task<PagedResult<DebtorDto>> Debtors([FromQuery] DebtorFilter filter, CancellationToken ct)
        => await _service.GetDebtorsAsync(filter, ct);

    [HttpGet("collections")]
    [HasPermission(PermissionCatalog.ReportsView)]
    public async Task<CollectionReportDto> Collections([FromQuery] DateTime? start, [FromQuery] DateTime? end,
        [FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetCollectionsReportAsync(start, end, siteId, ct);

    [HttpGet("income-expense")]
    [HasPermission(PermissionCatalog.ReportsView)]
    public async Task<IncomeExpenseReportDto> IncomeExpense([FromQuery] DateTime? start, [FromQuery] DateTime? end,
        [FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetIncomeExpenseReportAsync(start, end, siteId, ct);

    [HttpGet("budget-comparison")]
    [HasPermission(PermissionCatalog.ReportsView)]
    public async Task<BudgetComparisonDto> BudgetComparison([FromQuery] int? year, [FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetBudgetComparisonAsync(year, siteId, ct);

    [HttpGet("debtors/export")]
    [HasPermission(PermissionCatalog.ReportsView)]
    public async Task<IActionResult> ExportDebtors([FromQuery] DebtorFilter filter, CancellationToken ct)
    {
        filter.PageSize = 200;
        filter.Page = 1;
        var data = await _service.GetDebtorsAsync(filter, ct);

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Borçlu Villalar");
        string[] headers = { "Villa No", "Blok", "Malik", "Telefon", "Bakiye", "Gecikmiş Tutar", "Gecikmiş Borç", "En Eski Vade", "Son Ödeme" };
        for (var i = 0; i < headers.Length; i++)
        {
            ws.Cell(1, i + 1).Value = headers[i];
            ws.Cell(1, i + 1).Style.Font.Bold = true;
            ws.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
            ws.Cell(1, i + 1).Style.Font.FontColor = XLColor.White;
        }
        var row = 2;
        foreach (var d in data.Items)
        {
            ws.Cell(row, 1).Value = d.VillaNo;
            ws.Cell(row, 2).Value = d.BlockName;
            ws.Cell(row, 3).Value = d.OwnerName;
            ws.Cell(row, 4).Value = d.Phone;
            ws.Cell(row, 5).Value = d.Balance;
            ws.Cell(row, 6).Value = d.OverdueAmount;
            ws.Cell(row, 7).Value = d.OverdueCount;
            ws.Cell(row, 8).Value = d.OldestDueDate;
            ws.Cell(row, 9).Value = d.LastPaymentDate;
            row++;
        }
        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"borclu-villalar-{DateTime.Now:yyyyMMdd}.xlsx");
    }
}

[ApiController]
[Route("api/v1/documents")]
public class DocumentsController : ControllerBase
{
    private readonly IDocumentService _service;
    public DocumentsController(IDocumentService service) => _service = service;

    [HttpGet("folders")]
    [HasPermission(PermissionCatalog.DocumentsRead)]
    public async Task<IReadOnlyList<DocumentFolderDto>> Folders([FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetFoldersAsync(siteId, ct);

    [HttpPost("folders")]
    [HasPermission(PermissionCatalog.DocumentsWrite)]
    public async Task<DocumentFolderDto> CreateFolder([FromBody] CreateFolderRequest request, CancellationToken ct)
        => await _service.CreateFolderAsync(request, ct);

    [HttpGet]
    [HasPermission(PermissionCatalog.DocumentsRead)]
    public async Task<IReadOnlyList<DocumentDto>> List([FromQuery] long? siteId, [FromQuery] long? folderId,
        [FromQuery] long? villaId, [FromQuery] string? search, CancellationToken ct)
        => await _service.GetDocumentsAsync(siteId, folderId, villaId, search, ct);

    [HttpPost]
    [HasPermission(PermissionCatalog.DocumentsWrite)]
    [RequestSizeLimit(26_214_400)]
    public async Task<DocumentDto> Upload([FromForm] IFormFile file, [FromForm] string? title,
        [FromForm] long? folderId, [FromForm] long? villaId, [FromForm] string? description, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return await _service.UploadAsync(stream, file.FileName, file.ContentType, file.Length,
            title ?? file.FileName, folderId, villaId, description, ct);
    }

    [HttpGet("{id:long}/download")]
    [HasPermission(PermissionCatalog.DocumentsRead)]
    public async Task<IActionResult> Download(long id, CancellationToken ct)
    {
        var (stream, fileName, contentType) = await _service.DownloadAsync(id, ct);
        return File(stream, contentType, fileName);
    }

    [HttpDelete("{id:long}")]
    [HasPermission(PermissionCatalog.DocumentsWrite)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/settings")]
public class SettingsController : ControllerBase
{
    private readonly ISettingsService _service;
    public SettingsController(ISettingsService service) => _service = service;

    [HttpGet("site")]
    [HasPermission(PermissionCatalog.SettingsManage)]
    public async Task<SiteDto> Site([FromQuery] long? siteId, CancellationToken ct) => await _service.GetSiteAsync(siteId, ct);

    [HttpPut("site")]
    [HasPermission(PermissionCatalog.SettingsManage)]
    public async Task<SiteDto> UpdateSite([FromBody] UpdateSiteRequest request, CancellationToken ct)
        => await _service.UpdateSiteAsync(request, ct);

    [HttpGet("blocks")]
    [HasPermission(PermissionCatalog.SettingsManage)]
    public async Task<IReadOnlyList<BlockDetailDto>> Blocks([FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetBlocksAsync(siteId, ct);

    [HttpPost("blocks")]
    [HasPermission(PermissionCatalog.SettingsManage)]
    public async Task<BlockDetailDto> CreateBlock([FromBody] CreateBlockRequest request, CancellationToken ct)
        => await _service.CreateBlockAsync(request, ct);

    [HttpPut("blocks/{id:long}")]
    [HasPermission(PermissionCatalog.SettingsManage)]
    public async Task<BlockDetailDto> UpdateBlock(long id, [FromBody] CreateBlockRequest request, CancellationToken ct)
        => await _service.UpdateBlockAsync(id, request, ct);

    [HttpDelete("blocks/{id:long}")]
    [HasPermission(PermissionCatalog.SettingsManage)]
    public async Task<IActionResult> DeleteBlock(long id, CancellationToken ct)
    {
        await _service.DeleteBlockAsync(id, ct);
        return NoContent();
    }

    [HttpGet("users")]
    [HasPermission(PermissionCatalog.UsersManage)]
    public async Task<IReadOnlyList<AppUserDto>> Users(CancellationToken ct) => await _service.GetUsersAsync(ct);

    [HttpPost("users")]
    [HasPermission(PermissionCatalog.UsersManage)]
    public async Task<AppUserDto> CreateUser([FromBody] CreateUserRequest request, CancellationToken ct)
        => await _service.CreateUserAsync(request, ct);

    [HttpPut("users/{id:long}")]
    [HasPermission(PermissionCatalog.UsersManage)]
    public async Task<AppUserDto> UpdateUser(long id, [FromBody] UpdateUserRequest request, CancellationToken ct)
        => await _service.UpdateUserAsync(id, request, ct);

    [HttpDelete("users/{id:long}")]
    [HasPermission(PermissionCatalog.UsersManage)]
    public async Task<IActionResult> DeleteUser(long id, CancellationToken ct)
    {
        await _service.DeleteUserAsync(id, ct);
        return NoContent();
    }

    [HttpGet("roles")]
    [HasPermission(PermissionCatalog.UsersManage)]
    public async Task<IReadOnlyList<RoleDto>> Roles(CancellationToken ct) => await _service.GetRolesAsync(ct);

    [HttpGet("permissions")]
    [HasPermission(PermissionCatalog.UsersManage)]
    public async Task<IReadOnlyList<PermissionInfoDto>> Permissions(CancellationToken ct)
        => await _service.GetPermissionsAsync(ct);

    [HttpPost("roles")]
    [HasPermission(PermissionCatalog.UsersManage)]
    public async Task<RoleDto> CreateRole([FromBody] UpsertRoleRequest request, CancellationToken ct)
        => await _service.CreateRoleAsync(request, ct);

    [HttpPut("roles/{id:long}")]
    [HasPermission(PermissionCatalog.UsersManage)]
    public async Task<RoleDto> UpdateRole(long id, [FromBody] UpsertRoleRequest request, CancellationToken ct)
        => await _service.UpdateRoleAsync(id, request, ct);

    [HttpDelete("roles/{id:long}")]
    [HasPermission(PermissionCatalog.UsersManage)]
    public async Task<IActionResult> DeleteRole(long id, CancellationToken ct)
    {
        await _service.DeleteRoleAsync(id, ct);
        return NoContent();
    }

    [HttpPost("roles/{id:long}/users")]
    [HasPermission(PermissionCatalog.UsersManage)]
    public async Task<RoleDto> SetRoleUsers(long id, [FromBody] AssignRoleUsersRequest request, CancellationToken ct)
        => await _service.SetRoleUsersAsync(id, request, ct);

    [HttpPost("change-password")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        await _service.ChangePasswordAsync(request, ct);
        return NoContent();
    }
}
