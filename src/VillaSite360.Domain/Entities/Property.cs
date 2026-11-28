using VillaSite360.Domain.Common;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Domain.Entities;

public class Site : BaseEntity
{
    public long SiteId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? District { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? ManagerName { get; set; }
    public SiteStatus Status { get; set; } = SiteStatus.Active;

    public ICollection<Block> Blocks { get; set; } = new List<Block>();
    public ICollection<Villa> Villas { get; set; } = new List<Villa>();
}

public class Block : BaseEntity, ISiteScoped
{
    public long BlockId { get; set; }
    public long SiteId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public Site? Site { get; set; }
    public ICollection<Villa> Villas { get; set; } = new List<Villa>();
}

public class Villa : BaseEntity, ISiteScoped
{
    public long VillaId { get; set; }
    public long SiteId { get; set; }
    public long? BlockId { get; set; }
    public string VillaNo { get; set; } = string.Empty;
    public string? Address { get; set; }
    public decimal? NetArea { get; set; }
    public decimal? GrossArea { get; set; }
    public int? RoomCount { get; set; }
    public int? Floor { get; set; }
    public VillaStatus Status { get; set; } = VillaStatus.Active;
    public bool IsOccupied { get; set; }
    public string? Notes { get; set; }

    public Site? Site { get; set; }
    public Block? Block { get; set; }
    public ICollection<VillaOwner> Owners { get; set; } = new List<VillaOwner>();
    public ICollection<VillaTenant> Tenants { get; set; } = new List<VillaTenant>();
    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    public ICollection<Account> Accounts { get; set; } = new List<Account>();
}

public class Owner : BaseEntity, ISiteScoped
{
    public long OwnerId { get; set; }
    public long SiteId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? IdentityNumber { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public bool KvkkApproved { get; set; }
    public DateTime? KvkkApprovedDate { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<VillaOwner> Villas { get; set; } = new List<VillaOwner>();
    public ICollection<Account> Accounts { get; set; } = new List<Account>();
}

public class VillaOwner : BaseEntity, ISiteScoped
{
    public long VillaOwnerId { get; set; }
    public long SiteId { get; set; }
    public long VillaId { get; set; }
    public long OwnerId { get; set; }
    public decimal ShareRatio { get; set; } = 100m;
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; } = true;

    public Villa? Villa { get; set; }
    public Owner? Owner { get; set; }
}

public class Tenant : BaseEntity, ISiteScoped
{
    public long TenantId { get; set; }
    public long SiteId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? IdentityNumber { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Notes { get; set; }
    public bool KvkkApproved { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<VillaTenant> Villas { get; set; } = new List<VillaTenant>();
    public ICollection<Account> Accounts { get; set; } = new List<Account>();
}

public class VillaTenant : BaseEntity, ISiteScoped
{
    public long VillaTenantId { get; set; }
    public long SiteId { get; set; }
    public long VillaId { get; set; }
    public long TenantId { get; set; }
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EndDate { get; set; }
    public decimal? RentAmount { get; set; }
    public decimal? DepositAmount { get; set; }
    public bool IsActive { get; set; } = true;

    public Villa? Villa { get; set; }
    public Tenant? Tenant { get; set; }
}

public class Vehicle : BaseEntity, ISiteScoped
{
    public long VehicleId { get; set; }
    public long SiteId { get; set; }
    public long VillaId { get; set; }
    public string Plate { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string? Color { get; set; }

    public Villa? Villa { get; set; }
}

public class EmergencyContact : BaseEntity, ISiteScoped
{
    public long EmergencyContactId { get; set; }
    public long SiteId { get; set; }
    public long VillaId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Relation { get; set; }
    public string Phone { get; set; } = string.Empty;

    public Villa? Villa { get; set; }
}
