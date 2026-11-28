using VillaSite360.Domain.Common;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Domain.Entities;

public class Department : BaseEntity, ISiteScoped
{
    public long DepartmentId { get; set; }
    public long SiteId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class Position : BaseEntity, ISiteScoped
{
    public long PositionId { get; set; }
    public long SiteId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class Employee : BaseEntity, ISiteScoped
{
    public long EmployeeId { get; set; }
    public long SiteId { get; set; }
    public string EmployeeNo { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? IdentityNumber { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public DateTime HireDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? LeaveDate { get; set; }
    public long? DepartmentId { get; set; }
    public long? PositionId { get; set; }
    public decimal? Salary { get; set; }
    public string? BloodType { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;

    public string FullName => $"{FirstName} {LastName}".Trim();

    public Department? Department { get; set; }
    public Position? Position { get; set; }
    public ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();
    public ICollection<AdvanceRequest> AdvanceRequests { get; set; } = new List<AdvanceRequest>();
    public ICollection<Ticket> AssignedTickets { get; set; } = new List<Ticket>();
    public ICollection<Asset> AssignedAssets { get; set; } = new List<Asset>();
}

public class LeaveType : BaseEntity, ISiteScoped
{
    public long LeaveTypeId { get; set; }
    public long SiteId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DefaultDays { get; set; }
    public bool IsPaid { get; set; } = true;
}

public class LeaveRequest : BaseEntity, ISiteScoped
{
    public long LeaveRequestId { get; set; }
    public long SiteId { get; set; }
    public long EmployeeId { get; set; }
    public long LeaveTypeId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int DayCount { get; set; }
    public string? Reason { get; set; }
    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
    public long? ApprovedUserId { get; set; }
    public DateTime? ApprovedDate { get; set; }
    public string? ApproverNote { get; set; }

    public Employee? Employee { get; set; }
    public LeaveType? LeaveType { get; set; }
}

public class AdvanceRequest : BaseEntity, ISiteScoped
{
    public long AdvanceRequestId { get; set; }
    public long SiteId { get; set; }
    public long EmployeeId { get; set; }
    public DateTime RequestDate { get; set; } = DateTime.UtcNow.Date;
    public decimal Amount { get; set; }
    public string? Reason { get; set; }
    public int? InstallmentCount { get; set; }
    public AdvanceStatus Status { get; set; } = AdvanceStatus.Pending;
    public long? ApprovedUserId { get; set; }
    public DateTime? ApprovedDate { get; set; }
    public DateTime? PaymentDate { get; set; }
    public string? ApproverNote { get; set; }

    public Employee? Employee { get; set; }
}

public class AssetCategory : BaseEntity, ISiteScoped
{
    public long AssetCategoryId { get; set; }
    public long SiteId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }

    public ICollection<Asset> Assets { get; set; } = new List<Asset>();
}

public class Asset : BaseEntity, ISiteScoped
{
    public long AssetId { get; set; }
    public long SiteId { get; set; }
    public long AssetCategoryId { get; set; }
    public string AssetCode { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? SerialNumber { get; set; }
    public DateTime? PurchaseDate { get; set; }
    public decimal? PurchaseAmount { get; set; }
    public DateTime? WarrantyEndDate { get; set; }
    public AssetStatus Status { get; set; } = AssetStatus.Active;
    public long? AssignedEmployeeId { get; set; }
    public string? Notes { get; set; }

    public AssetCategory? Category { get; set; }
    public Employee? AssignedEmployee { get; set; }
    public ICollection<MaintenancePlan> MaintenancePlans { get; set; } = new List<MaintenancePlan>();
    public ICollection<MaintenanceRecord> MaintenanceRecords { get; set; } = new List<MaintenanceRecord>();
}

public class MaintenancePlan : BaseEntity, ISiteScoped
{
    public long MaintenancePlanId { get; set; }
    public long SiteId { get; set; }
    public long AssetId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int PeriodicityDays { get; set; } = 30;
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? LastMaintenanceDate { get; set; }
    public DateTime NextMaintenanceDate { get; set; } = DateTime.UtcNow.Date.AddDays(30);
    public decimal? EstimatedCost { get; set; }
    public string? Vendor { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }

    public Asset? Asset { get; set; }
    public ICollection<MaintenanceRecord> Records { get; set; } = new List<MaintenanceRecord>();
}

public class MaintenanceRecord : BaseEntity, ISiteScoped
{
    public long MaintenanceRecordId { get; set; }
    public long SiteId { get; set; }
    public long AssetId { get; set; }
    public long? MaintenancePlanId { get; set; }
    public DateTime MaintenanceDate { get; set; } = DateTime.UtcNow.Date;
    public string Description { get; set; } = string.Empty;
    public decimal? Cost { get; set; }
    public string? Vendor { get; set; }
    public string? PerformedBy { get; set; }

    public Asset? Asset { get; set; }
    public MaintenancePlan? Plan { get; set; }
}
