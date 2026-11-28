using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Entities;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Application.Features.Hr;

public class EmployeeFilter : PageRequest
{
    public long? SiteId { get; set; }
    public string? Search { get; set; }
    public long? DepartmentId { get; set; }
    public bool? IsActive { get; set; } = true;
}

public record EmployeeListItemDto(long EmployeeId, string EmployeeNo, string FullName, string? Department,
    string? Position, string? Phone, string? Email, DateTime HireDate, bool IsActive, decimal? Salary, int OpenLeaveRequests);
public record EmployeeDetailDto(long EmployeeId, string EmployeeNo, string FirstName, string LastName, string? IdentityNumber,
    string? Phone, string? Email, DateTime HireDate, DateTime? LeaveDate, long? DepartmentId, string? DepartmentName,
    long? PositionId, string? PositionName, decimal? Salary, string? BloodType, string? Address, string? Notes, bool IsActive);
public record UpsertEmployeeRequest(string EmployeeNo, string FirstName, string LastName, string? IdentityNumber,
    string? Phone, string? Email, DateTime HireDate, DateTime? LeaveDate, long? DepartmentId, long? PositionId,
    decimal? Salary, string? BloodType, string? Address, string? Notes, bool IsActive = true);
public record DepartmentDto(long DepartmentId, string Name, int EmployeeCount);
public record PositionDto(long PositionId, string Name);
public record LeaveTypeDto(long LeaveTypeId, string Name, int DefaultDays, bool IsPaid);
public record LeaveRequestDto(long LeaveRequestId, long EmployeeId, string EmployeeName, string LeaveType,
    DateTime StartDate, DateTime EndDate, int DayCount, LeaveStatus Status, string? Reason, string? ApproverNote, DateTime CreatedDate);
public record CreateLeaveRequest(long EmployeeId, long LeaveTypeId, DateTime StartDate, DateTime EndDate, string? Reason);
public record AdvanceRequestDto(long AdvanceRequestId, long EmployeeId, string EmployeeName, DateTime RequestDate,
    decimal Amount, int? InstallmentCount, AdvanceStatus Status, string? Reason, DateTime? ApprovedDate, DateTime? PaymentDate);
public record CreateAdvanceRequest(long EmployeeId, decimal Amount, int? InstallmentCount, string? Reason);
public record PayrollSummaryDto(int Year, int Month, int ActiveEmployeeCount, decimal TotalSalary, decimal PaidAdvances,
    decimal TotalCost, IReadOnlyList<PayrollLineDto> Lines);
public record PayrollLineDto(long EmployeeId, string FullName, string? Department, decimal? Salary);

public interface IHrService
{
    Task<PagedResult<EmployeeListItemDto>> GetEmployeesAsync(EmployeeFilter filter, CancellationToken ct = default);
    Task<EmployeeDetailDto> GetEmployeeAsync(long id, CancellationToken ct = default);
    Task<EmployeeDetailDto> CreateEmployeeAsync(UpsertEmployeeRequest request, CancellationToken ct = default);
    Task<EmployeeDetailDto> UpdateEmployeeAsync(long id, UpsertEmployeeRequest request, CancellationToken ct = default);
    Task DeleteEmployeeAsync(long id, CancellationToken ct = default);
    Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(long? siteId, CancellationToken ct = default);
    Task<IReadOnlyList<PositionDto>> GetPositionsAsync(long? siteId, CancellationToken ct = default);
    Task<IReadOnlyList<LeaveTypeDto>> GetLeaveTypesAsync(long? siteId, CancellationToken ct = default);
    Task<IReadOnlyList<LeaveRequestDto>> GetLeaveRequestsAsync(LeaveStatus? status, CancellationToken ct = default);
    Task<LeaveRequestDto> CreateLeaveRequestAsync(CreateLeaveRequest request, CancellationToken ct = default);
    Task<LeaveRequestDto> DecideLeaveAsync(long id, bool approve, string? note, CancellationToken ct = default);
    Task<IReadOnlyList<AdvanceRequestDto>> GetAdvanceRequestsAsync(AdvanceStatus? status, CancellationToken ct = default);
    Task<AdvanceRequestDto> CreateAdvanceRequestAsync(CreateAdvanceRequest request, CancellationToken ct = default);
    Task<AdvanceRequestDto> DecideAdvanceAsync(long id, bool approve, string? note, CancellationToken ct = default);
    Task<PayrollSummaryDto> GetPayrollSummaryAsync(int? year, int? month, CancellationToken ct = default);
}

public class HrService : IHrService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public HrService(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }

    public async Task<PagedResult<EmployeeListItemDto>> GetEmployeesAsync(EmployeeFilter f, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(f.SiteId, _user);
        var q = _db.Employees.AsNoTracking().Where(e => e.SiteId == siteId);
        if (f.IsActive.HasValue) q = q.Where(e => e.IsActive == f.IsActive);
        if (f.DepartmentId is > 0) q = q.Where(e => e.DepartmentId == f.DepartmentId);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim().ToLower();
            q = q.Where(e => (e.FirstName + " " + e.LastName).ToLower().Contains(s) || e.EmployeeNo.ToLower().Contains(s)
                || (e.Phone ?? "").Contains(s));
        }
        q = q.OrderBy(e => e.FirstName).ThenBy(e => e.LastName);
        var total = await q.CountAsync(ct);
        var items = await q.Skip(f.Skip).Take(f.PageSize).Select(e => new EmployeeListItemDto(
            e.EmployeeId, e.EmployeeNo, e.FirstName + " " + e.LastName, e.Department!.Name, e.Position!.Name,
            e.Phone, e.Email, e.HireDate, e.IsActive, e.Salary,
            e.LeaveRequests.Count(l => l.Status == LeaveStatus.Pending))).ToListAsync(ct);
        return new PagedResult<EmployeeListItemDto> { Items = items, Page = f.Page, PageSize = f.PageSize, TotalCount = total };
    }

    public async Task<EmployeeDetailDto> GetEmployeeAsync(long id, CancellationToken ct = default)
    {
        var e = await _db.Employees.AsNoTracking().Include(x => x.Department).Include(x => x.Position)
            .FirstOrDefaultAsync(x => x.EmployeeId == id, ct) ?? throw AppException.NotFound("Personel bulunamadı.");
        EnsureSite(e.SiteId);
        return new EmployeeDetailDto(e.EmployeeId, e.EmployeeNo, e.FirstName, e.LastName, e.IdentityNumber, e.Phone, e.Email,
            e.HireDate, e.LeaveDate, e.DepartmentId, e.Department?.Name, e.PositionId, e.Position?.Name, e.Salary,
            e.BloodType, e.Address, e.Notes, e.IsActive);
    }

    public async Task<EmployeeDetailDto> CreateEmployeeAsync(UpsertEmployeeRequest r, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        if (string.IsNullOrWhiteSpace(r.FirstName) || string.IsNullOrWhiteSpace(r.LastName))
            throw new AppException("Ad ve soyad zorunludur.");
        if (await _db.Employees.AnyAsync(x => x.SiteId == siteId && x.EmployeeNo == r.EmployeeNo, ct))
            throw AppException.Conflict("Bu personel numarası zaten kullanılıyor.");

        var entity = new Employee
        {
            SiteId = siteId, EmployeeNo = r.EmployeeNo.Trim(), FirstName = r.FirstName.Trim(), LastName = r.LastName.Trim(),
            IdentityNumber = r.IdentityNumber, Phone = r.Phone, Email = r.Email, HireDate = r.HireDate, LeaveDate = r.LeaveDate,
            DepartmentId = r.DepartmentId, PositionId = r.PositionId, Salary = r.Salary, BloodType = r.BloodType,
            Address = r.Address, Notes = r.Notes, IsActive = r.IsActive, CreatedUserId = _user.UserId
        };
        _db.Employees.Add(entity);
        await _db.SaveChangesAsync(ct);
        return await GetEmployeeAsync(entity.EmployeeId, ct);
    }

    public async Task<EmployeeDetailDto> UpdateEmployeeAsync(long id, UpsertEmployeeRequest r, CancellationToken ct = default)
    {
        var e = await _db.Employees.FirstOrDefaultAsync(x => x.EmployeeId == id, ct) ?? throw AppException.NotFound("Personel bulunamadı.");
        EnsureSite(e.SiteId);
        e.EmployeeNo = r.EmployeeNo.Trim();
        e.FirstName = r.FirstName.Trim();
        e.LastName = r.LastName.Trim();
        e.IdentityNumber = r.IdentityNumber;
        e.Phone = r.Phone;
        e.Email = r.Email;
        e.HireDate = r.HireDate;
        e.LeaveDate = r.LeaveDate;
        e.DepartmentId = r.DepartmentId;
        e.PositionId = r.PositionId;
        e.Salary = r.Salary;
        e.BloodType = r.BloodType;
        e.Address = r.Address;
        e.Notes = r.Notes;
        e.IsActive = r.IsActive;
        e.UpdatedDate = DateTime.UtcNow;
        e.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);
        return await GetEmployeeAsync(id, ct);
    }

    public async Task DeleteEmployeeAsync(long id, CancellationToken ct = default)
    {
        var e = await _db.Employees.FirstOrDefaultAsync(x => x.EmployeeId == id, ct) ?? throw AppException.NotFound("Personel bulunamadı.");
        EnsureSite(e.SiteId);
        e.IsDeleted = true;
        e.IsActive = false;
        e.LeaveDate ??= DateTime.UtcNow.Date;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var departments = await _db.Departments.AsNoTracking().Where(d => d.SiteId == resolved).OrderBy(d => d.Name)
            .Select(d => new { d.DepartmentId, d.Name }).ToListAsync(ct);
        var counts = await _db.Employees.AsNoTracking().Where(e => e.SiteId == resolved && e.DepartmentId != null && !e.IsDeleted)
            .GroupBy(e => e.DepartmentId!.Value).Select(g => new { DepartmentId = g.Key, Count = g.Count() }).ToListAsync(ct);
        return departments.Select(d => new DepartmentDto(d.DepartmentId, d.Name,
            counts.FirstOrDefault(c => c.DepartmentId == d.DepartmentId)?.Count ?? 0)).ToList();
    }

    public async Task<IReadOnlyList<PositionDto>> GetPositionsAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        return await _db.Positions.AsNoTracking().Where(p => p.SiteId == resolved).OrderBy(p => p.Name)
            .Select(p => new PositionDto(p.PositionId, p.Name)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<LeaveTypeDto>> GetLeaveTypesAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        return await _db.LeaveTypes.AsNoTracking().Where(t => t.SiteId == resolved).OrderBy(t => t.Name)
            .Select(t => new LeaveTypeDto(t.LeaveTypeId, t.Name, t.DefaultDays, t.IsPaid)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<LeaveRequestDto>> GetLeaveRequestsAsync(LeaveStatus? status, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var q = _db.LeaveRequests.AsNoTracking().Where(l => l.SiteId == siteId);
        if (status.HasValue) q = q.Where(l => l.Status == status);
        return await q.OrderByDescending(l => l.CreatedDate).Take(200).Select(l => new LeaveRequestDto(
            l.LeaveRequestId, l.EmployeeId, l.Employee!.FirstName + " " + l.Employee.LastName, l.LeaveType!.Name,
            l.StartDate, l.EndDate, l.DayCount, l.Status, l.Reason, l.ApproverNote, l.CreatedDate)).ToListAsync(ct);
    }

    public async Task<LeaveRequestDto> CreateLeaveRequestAsync(CreateLeaveRequest r, CancellationToken ct = default)
    {
        if (r.EndDate < r.StartDate) throw new AppException("Bitiş tarihi başlangıçtan önce olamaz.");
        var siteId = Scope.SiteId(null, _user);
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.EmployeeId == r.EmployeeId && e.SiteId == siteId, ct)
                       ?? throw AppException.NotFound("Personel bulunamadı.");
        var type = await _db.LeaveTypes.FirstOrDefaultAsync(t => t.LeaveTypeId == r.LeaveTypeId, ct)
                   ?? throw AppException.NotFound("İzin türü bulunamadı.");

        var entity = new LeaveRequest
        {
            SiteId = siteId, EmployeeId = r.EmployeeId, LeaveTypeId = r.LeaveTypeId,
            StartDate = r.StartDate.Date, EndDate = r.EndDate.Date,
            DayCount = Math.Max(1, (r.EndDate.Date - r.StartDate.Date).Days + 1),
            Reason = r.Reason, Status = LeaveStatus.Pending, CreatedUserId = _user.UserId
        };
        _db.LeaveRequests.Add(entity);
        await _db.SaveChangesAsync(ct);

        return new LeaveRequestDto(entity.LeaveRequestId, employee.EmployeeId, employee.FullName, type.Name,
            entity.StartDate, entity.EndDate, entity.DayCount, entity.Status, entity.Reason, null, entity.CreatedDate);
    }

    public async Task<LeaveRequestDto> DecideLeaveAsync(long id, bool approve, string? note, CancellationToken ct = default)
    {
        var l = await _db.LeaveRequests.Include(x => x.Employee).Include(x => x.LeaveType)
            .FirstOrDefaultAsync(x => x.LeaveRequestId == id, ct) ?? throw AppException.NotFound("İzin talebi bulunamadı.");
        EnsureSite(l.SiteId);
        l.Status = approve ? LeaveStatus.Approved : LeaveStatus.Rejected;
        l.ApproverNote = note;
        l.ApprovedDate = DateTime.UtcNow;
        l.ApprovedUserId = _user.UserId;
        l.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return new LeaveRequestDto(l.LeaveRequestId, l.EmployeeId, l.Employee?.FullName ?? "", l.LeaveType?.Name ?? "",
            l.StartDate, l.EndDate, l.DayCount, l.Status, l.Reason, l.ApproverNote, l.CreatedDate);
    }

    public async Task<IReadOnlyList<AdvanceRequestDto>> GetAdvanceRequestsAsync(AdvanceStatus? status, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var q = _db.AdvanceRequests.AsNoTracking().Where(a => a.SiteId == siteId);
        if (status.HasValue) q = q.Where(a => a.Status == status);
        return await q.OrderByDescending(a => a.CreatedDate).Take(200).Select(a => new AdvanceRequestDto(
            a.AdvanceRequestId, a.EmployeeId, a.Employee!.FirstName + " " + a.Employee.LastName, a.RequestDate,
            a.Amount, a.InstallmentCount, a.Status, a.Reason, a.ApprovedDate, a.PaymentDate)).ToListAsync(ct);
    }

    public async Task<AdvanceRequestDto> CreateAdvanceRequestAsync(CreateAdvanceRequest r, CancellationToken ct = default)
    {
        if (r.Amount <= 0) throw new AppException("Avans tutarı 0'dan büyük olmalıdır.");
        var siteId = Scope.SiteId(null, _user);
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.EmployeeId == r.EmployeeId && e.SiteId == siteId, ct)
                       ?? throw AppException.NotFound("Personel bulunamadı.");
        var entity = new AdvanceRequest
        {
            SiteId = siteId, EmployeeId = r.EmployeeId, Amount = r.Amount, InstallmentCount = r.InstallmentCount,
            Reason = r.Reason, Status = AdvanceStatus.Pending, RequestDate = DateTime.UtcNow.Date, CreatedUserId = _user.UserId
        };
        _db.AdvanceRequests.Add(entity);
        await _db.SaveChangesAsync(ct);
        return new AdvanceRequestDto(entity.AdvanceRequestId, employee.EmployeeId, employee.FullName, entity.RequestDate,
            entity.Amount, entity.InstallmentCount, entity.Status, entity.Reason, null, null);
    }

    public async Task<AdvanceRequestDto> DecideAdvanceAsync(long id, bool approve, string? note, CancellationToken ct = default)
    {
        var a = await _db.AdvanceRequests.Include(x => x.Employee)
            .FirstOrDefaultAsync(x => x.AdvanceRequestId == id, ct) ?? throw AppException.NotFound("Avans talebi bulunamadı.");
        EnsureSite(a.SiteId);
        a.Status = approve ? AdvanceStatus.Approved : AdvanceStatus.Rejected;
        a.ApproverNote = note;
        a.ApprovedDate = DateTime.UtcNow;
        a.ApprovedUserId = _user.UserId;
        a.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return new AdvanceRequestDto(a.AdvanceRequestId, a.EmployeeId, a.Employee?.FullName ?? "", a.RequestDate,
            a.Amount, a.InstallmentCount, a.Status, a.Reason, a.ApprovedDate, a.PaymentDate);
    }

    public async Task<PayrollSummaryDto> GetPayrollSummaryAsync(int? year, int? month, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var y = year ?? DateTime.UtcNow.Year;
        var m = month ?? DateTime.UtcNow.Month;
        var start = new DateTime(y, m, 1);
        var end = start.AddMonths(1);

        var employees = await _db.Employees.AsNoTracking().Include(e => e.Department)
            .Where(e => e.SiteId == siteId && e.IsActive && !e.IsDeleted).ToListAsync(ct);

        var advances = (decimal)await _db.AdvanceRequests.Where(a => a.SiteId == siteId && a.Status == AdvanceStatus.Approved &&
                a.RequestDate >= start && a.RequestDate < end).SumAsync(a => (double)a.Amount, ct);

        var totalSalary = employees.Sum(e => e.Salary ?? 0);
        var lines = employees.Select(e => new PayrollLineDto(e.EmployeeId, e.FullName, e.Department?.Name, e.Salary)).ToList();

        return new PayrollSummaryDto(y, m, employees.Count, totalSalary, advances, totalSalary + advances, lines);
    }

    private void EnsureSite(long siteId)
    {
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && _user.SiteId != siteId)
            throw AppException.Forbidden("Bu siteye erişim yetkiniz yok.");
    }
}
