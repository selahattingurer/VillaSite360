using VillaSite360.Domain.Common;

namespace VillaSite360.Domain.Entities;

public class User : BaseEntity, ISiteScoped
{
    public long UserId { get; set; }
    public long SiteId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginDate { get; set; }
    public int FailedLoginCount { get; set; }
    public DateTime? LockedUntil { get; set; }
    public long? OwnerId { get; set; }
    public long? TenantId { get; set; }
    public long? VillaId { get; set; }

    public Site? Site { get; set; }
    public ICollection<UserRole> Roles { get; set; } = new List<UserRole>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}

public class Role : BaseEntity
{
    public long RoleId { get; set; }
    public long? SiteId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystem { get; set; }

    public ICollection<RolePermission> Permissions { get; set; } = new List<RolePermission>();
    public ICollection<UserRole> Users { get; set; } = new List<UserRole>();
}

public class Permission : BaseEntity
{
    public long PermissionId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
}

public class UserRole : BaseEntity
{
    public long UserRoleId { get; set; }
    public long UserId { get; set; }
    public long RoleId { get; set; }

    public User? User { get; set; }
    public Role? Role { get; set; }
}

public class RolePermission : BaseEntity
{
    public long RolePermissionId { get; set; }
    public long RoleId { get; set; }
    public long PermissionId { get; set; }

    public Role? Role { get; set; }
    public Permission? Permission { get; set; }
}

public class UserSite : BaseEntity
{
    public long UserSiteId { get; set; }
    public long UserId { get; set; }
    public long SiteId { get; set; }
    public bool IsDefault { get; set; }
}

public class RefreshToken : BaseEntity
{
    public long RefreshTokenId { get; set; }
    public long UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresDate { get; set; }
    public DateTime? RevokedDate { get; set; }
    public string? ReplacedByTokenHash { get; set; }
    public string? CreatedByIp { get; set; }

    public User? User { get; set; }
}

public class AuditLog
{
    public long AuditLogId { get; set; }
    public long? SiteId { get; set; }
    public long? UserId { get; set; }
    public string TableName { get; set; } = string.Empty;
    public long? RecordId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public Guid? CorrelationId { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}

public class LoginLog
{
    public long LoginLogId { get; set; }
    public long? UserId { get; set; }
    public string? Email { get; set; }
    public bool IsSuccess { get; set; }
    public string? FailureReason { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
