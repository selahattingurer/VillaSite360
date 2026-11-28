namespace VillaSite360.Domain.Common;

/// <summary>Denetim alanlarını taşıyan temel entity.</summary>
public abstract class BaseEntity
{
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public long? CreatedUserId { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public long? UpdatedUserId { get; set; }
    public bool IsDeleted { get; set; }
}

/// <summary>Site kapsamlı iş entity'leri için ortak arayüz.</summary>
public interface ISiteScoped
{
    long SiteId { get; set; }
}
