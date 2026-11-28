using VillaSite360.Domain.Common;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Domain.Entities;

public class TicketCategory : BaseEntity, ISiteScoped
{
    public long TicketCategoryId { get; set; }
    public long SiteId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Color { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Ticket : BaseEntity, ISiteScoped
{
    public long TicketId { get; set; }
    public long SiteId { get; set; }
    public long? VillaId { get; set; }
    public long TicketCategoryId { get; set; }
    public string TicketNo { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public TicketPriority Priority { get; set; } = TicketPriority.Normal;
    public DateTime OpenDate { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedDate { get; set; }
    public long? AssignedEmployeeId { get; set; }
    public long? CreatedByUserId { get; set; }
    public int? SatisfactionRating { get; set; }
    public string? SatisfactionComment { get; set; }

    public Villa? Villa { get; set; }
    public TicketCategory? Category { get; set; }
    public Employee? AssignedEmployee { get; set; }
    public ICollection<TicketHistory> History { get; set; } = new List<TicketHistory>();
}

public class TicketHistory : BaseEntity, ISiteScoped
{
    public long TicketHistoryId { get; set; }
    public long SiteId { get; set; }
    public long TicketId { get; set; }
    public string Action { get; set; } = string.Empty;
    public TicketStatus? OldStatus { get; set; }
    public TicketStatus? NewStatus { get; set; }
    public string? Note { get; set; }
    public long? UserId { get; set; }

    public Ticket? Ticket { get; set; }
}

public class Announcement : BaseEntity, ISiteScoped
{
    public long AnnouncementId { get; set; }
    public long SiteId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public AnnouncementType Type { get; set; } = AnnouncementType.Info;
    public AnnouncementTarget Target { get; set; } = AnnouncementTarget.All;
    public string? BlockIds { get; set; }
    public string? VillaIds { get; set; }
    public DateTime PublishDate { get; set; } = DateTime.UtcNow;
    public DateTime? ExpireDate { get; set; }
    public bool IsPublished { get; set; } = true;
    public bool IsPinned { get; set; }
    public string? AttachmentPath { get; set; }
    public long? CreatedByUserId { get; set; }

    public ICollection<AnnouncementRead> Reads { get; set; } = new List<AnnouncementRead>();
}

public class AnnouncementRead : BaseEntity
{
    public long AnnouncementReadId { get; set; }
    public long AnnouncementId { get; set; }
    public long UserId { get; set; }
    public DateTime ReadDate { get; set; } = DateTime.UtcNow;

    public Announcement? Announcement { get; set; }
}

public class Notification : BaseEntity, ISiteScoped
{
    public long NotificationId { get; set; }
    public long SiteId { get; set; }
    public long UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType Type { get; set; } = NotificationType.Info;
    public bool IsRead { get; set; }
    public string? Link { get; set; }
    public DateTime? ReadDate { get; set; }
}

public class NotificationTemplate : BaseEntity, ISiteScoped
{
    public long NotificationTemplateId { get; set; }
    public long SiteId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Channel { get; set; } = "InApp";
    public bool IsActive { get; set; } = true;
}

public class DocumentFolder : BaseEntity, ISiteScoped
{
    public long DocumentFolderId { get; set; }
    public long SiteId { get; set; }
    public long? ParentFolderId { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<Document> Documents { get; set; } = new List<Document>();
}

public class Document : BaseEntity, ISiteScoped
{
    public long DocumentId { get; set; }
    public long SiteId { get; set; }
    public long? DocumentFolderId { get; set; }
    public long? VillaId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string StoredName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long SizeBytes { get; set; }
    public string? Description { get; set; }
    public long? UploadedByUserId { get; set; }
    public bool IsPublic { get; set; }

    public DocumentFolder? Folder { get; set; }
    public Villa? Villa { get; set; }
}
