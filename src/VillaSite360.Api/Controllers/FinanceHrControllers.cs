using Microsoft.AspNetCore.Mvc;
using VillaSite360.Api.Auth;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.Finance;
using VillaSite360.Application.Features.Hr;

namespace VillaSite360.Api.Controllers;

[ApiController]
[Route("api/v1")]
public class FinanceController : ControllerBase
{
    private readonly IFinanceService _service;
    public FinanceController(IFinanceService service) => _service = service;

    [HttpGet("cash-accounts")]
    [HasPermission(PermissionCatalog.FinanceRead)]
    public async Task<IReadOnlyList<CashAccountDto>> CashAccounts([FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetCashAccountsAsync(siteId, ct);

    [HttpGet("bank-accounts")]
    [HasPermission(PermissionCatalog.FinanceRead)]
    public async Task<IReadOnlyList<BankAccountDto>> BankAccounts([FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetBankAccountsAsync(siteId, ct);

    [HttpGet("income-categories")]
    [HasPermission(PermissionCatalog.FinanceRead)]
    public async Task<IReadOnlyList<CategoryDto>> IncomeCategories([FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetIncomeCategoriesAsync(siteId, ct);

    [HttpGet("expense-categories")]
    [HasPermission(PermissionCatalog.FinanceRead)]
    public async Task<IReadOnlyList<CategoryDto>> ExpenseCategories([FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetExpenseCategoriesAsync(siteId, ct);

    [HttpPost("income-categories")]
    [HasPermission(PermissionCatalog.FinanceWrite)]
    public async Task<object> CreateIncomeCategory([FromBody] CreateCategoryBody body, CancellationToken ct)
    {
        var result = await _service.CreateIncomeCategoryAsync(body.Name, body.Code, null, ct);
        return new { result.IncomeCategoryId, result.Name, result.Code };
    }

    [HttpPost("expense-categories")]
    [HasPermission(PermissionCatalog.FinanceWrite)]
    public async Task<object> CreateExpenseCategory([FromBody] CreateCategoryBody body, CancellationToken ct)
    {
        var result = await _service.CreateExpenseCategoryAsync(body.Name, body.Code, null, ct);
        return new { result.ExpenseCategoryId, result.Name, result.Code };
    }

    [HttpGet("incomes")]
    [HasPermission(PermissionCatalog.FinanceRead)]
    public async Task<PagedResult<IncomeListItemDto>> Incomes([FromQuery] FinanceFilter filter, CancellationToken ct)
        => await _service.GetIncomesAsync(filter, ct);

    [HttpPost("incomes")]
    [HasPermission(PermissionCatalog.FinanceWrite)]
    public async Task<IncomeListItemDto> CreateIncome([FromBody] CreateIncomeRequest request, CancellationToken ct)
        => await _service.CreateIncomeAsync(request, ct);

    [HttpDelete("incomes/{id:long}")]
    [HasPermission(PermissionCatalog.FinanceWrite)]
    public async Task<IActionResult> DeleteIncome(long id, CancellationToken ct)
    {
        await _service.DeleteIncomeAsync(id, ct);
        return NoContent();
    }

    [HttpGet("expenses")]
    [HasPermission(PermissionCatalog.FinanceRead)]
    public async Task<PagedResult<ExpenseListItemDto>> Expenses([FromQuery] FinanceFilter filter, CancellationToken ct)
        => await _service.GetExpensesAsync(filter, ct);

    [HttpPost("expenses")]
    [HasPermission(PermissionCatalog.FinanceWrite)]
    public async Task<ExpenseListItemDto> CreateExpense([FromBody] CreateExpenseRequest request, CancellationToken ct)
        => await _service.CreateExpenseAsync(request, ct);

    [HttpDelete("expenses/{id:long}")]
    [HasPermission(PermissionCatalog.FinanceWrite)]
    public async Task<IActionResult> DeleteExpense(long id, CancellationToken ct)
    {
        await _service.DeleteExpenseAsync(id, ct);
        return NoContent();
    }

    [HttpPost("transfers")]
    [HasPermission(PermissionCatalog.FinanceWrite)]
    public async Task<IActionResult> Transfer([FromBody] CreateTransferRequest request, CancellationToken ct)
    {
        await _service.CreateTransferAsync(request, ct);
        return NoContent();
    }
}

public record CreateCategoryBody(string Name, string Code);

[ApiController]
[Route("api/v1")]
public class HrController : ControllerBase
{
    private readonly IHrService _service;
    public HrController(IHrService service) => _service = service;

    [HttpGet("employees")]
    [HasPermission(PermissionCatalog.EmployeesRead)]
    public async Task<PagedResult<EmployeeListItemDto>> Employees([FromQuery] EmployeeFilter filter, CancellationToken ct)
        => await _service.GetEmployeesAsync(filter, ct);

    [HttpGet("employees/{id:long}")]
    [HasPermission(PermissionCatalog.EmployeesRead)]
    public async Task<EmployeeDetailDto> Employee(long id, CancellationToken ct) => await _service.GetEmployeeAsync(id, ct);

    [HttpPost("employees")]
    [HasPermission(PermissionCatalog.EmployeesWrite)]
    public async Task<EmployeeDetailDto> CreateEmployee([FromBody] UpsertEmployeeRequest request, CancellationToken ct)
        => await _service.CreateEmployeeAsync(request, ct);

    [HttpPut("employees/{id:long}")]
    [HasPermission(PermissionCatalog.EmployeesWrite)]
    public async Task<EmployeeDetailDto> UpdateEmployee(long id, [FromBody] UpsertEmployeeRequest request, CancellationToken ct)
        => await _service.UpdateEmployeeAsync(id, request, ct);

    [HttpDelete("employees/{id:long}")]
    [HasPermission(PermissionCatalog.EmployeesWrite)]
    public async Task<IActionResult> DeleteEmployee(long id, CancellationToken ct)
    {
        await _service.DeleteEmployeeAsync(id, ct);
        return NoContent();
    }

    [HttpGet("departments")]
    [HasPermission(PermissionCatalog.EmployeesRead)]
    public async Task<IReadOnlyList<DepartmentDto>> Departments([FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetDepartmentsAsync(siteId, ct);

    [HttpGet("positions")]
    [HasPermission(PermissionCatalog.EmployeesRead)]
    public async Task<IReadOnlyList<PositionDto>> Positions([FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetPositionsAsync(siteId, ct);

    [HttpGet("leave-types")]
    [HasPermission(PermissionCatalog.EmployeesRead)]
    public async Task<IReadOnlyList<LeaveTypeDto>> LeaveTypes([FromQuery] long? siteId, CancellationToken ct)
        => await _service.GetLeaveTypesAsync(siteId, ct);

    [HttpGet("leave-requests")]
    [HasPermission(PermissionCatalog.EmployeesRead)]
    public async Task<IReadOnlyList<LeaveRequestDto>> LeaveRequests([FromQuery] Domain.Enums.LeaveStatus? status, CancellationToken ct)
        => await _service.GetLeaveRequestsAsync(status, ct);

    [HttpPost("leave-requests")]
    [HasPermission(PermissionCatalog.EmployeesWrite)]
    public async Task<LeaveRequestDto> CreateLeave([FromBody] CreateLeaveRequest request, CancellationToken ct)
        => await _service.CreateLeaveRequestAsync(request, ct);

    [HttpPost("leave-requests/{id:long}/decide")]
    [HasPermission(PermissionCatalog.EmployeesWrite)]
    public async Task<LeaveRequestDto> DecideLeave(long id, [FromQuery] bool approve, [FromQuery] string? note, CancellationToken ct)
        => await _service.DecideLeaveAsync(id, approve, note, ct);

    [HttpGet("advance-requests")]
    [HasPermission(PermissionCatalog.EmployeesRead)]
    public async Task<IReadOnlyList<AdvanceRequestDto>> AdvanceRequests([FromQuery] Domain.Enums.AdvanceStatus? status, CancellationToken ct)
        => await _service.GetAdvanceRequestsAsync(status, ct);

    [HttpPost("advance-requests")]
    [HasPermission(PermissionCatalog.EmployeesWrite)]
    public async Task<AdvanceRequestDto> CreateAdvance([FromBody] CreateAdvanceRequest request, CancellationToken ct)
        => await _service.CreateAdvanceRequestAsync(request, ct);

    [HttpPost("advance-requests/{id:long}/decide")]
    [HasPermission(PermissionCatalog.EmployeesWrite)]
    public async Task<AdvanceRequestDto> DecideAdvance(long id, [FromQuery] bool approve, [FromQuery] string? note, CancellationToken ct)
        => await _service.DecideAdvanceAsync(id, approve, note, ct);

    [HttpGet("payroll-summary")]
    [HasPermission(PermissionCatalog.EmployeesRead)]
    public async Task<PayrollSummaryDto> Payroll([FromQuery] int? year, [FromQuery] int? month, CancellationToken ct)
        => await _service.GetPayrollSummaryAsync(year, month, ct);
}
