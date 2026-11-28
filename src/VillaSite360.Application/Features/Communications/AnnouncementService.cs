using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Entities;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Application.Features.Communications;

public class AnnouncementFilter : PageRequest
{
    public long? SiteId { get; set; }
    public string? Search { get; set; }
    public bool? IsPublished { get; set; }
    public AnnouncementType? Type { get; set; }
    public bool IncludeExpired { get; set; } = true;
}

public record AnnouncementListItemDto(long AnnouncementId, string Title, string Type, string Target, DateTime PublishDate,
    DateTime? ExpireDate, bool IsPublished, bool IsPinned, int ReadCount, int TargetCount);
public record AnnouncementDetailDto(long AnnouncementId, string Title, string Content, string Type, string Target,
    string? BlockIds, string? VillaIds, DateTime PublishDate, DateTime? ExpireDate, bool IsPublished, bool IsPinned,
    string? AttachmentPath, int ReadCount, bool IsRead, DateTime? CreatedDate);
public record CreateAnnouncementRequest(string Title, string Content, AnnouncementType Type = AnnouncementType.Info,
    AnnouncementTarget Target = AnnouncementTarget.All, string? BlockIds = null, string? VillaIds = null,
    DateTime? PublishDate = null, DateTime? ExpireDate = null, bool IsPublished = true, bool IsPinned = false);

public interface IAnnouncementService
{
    Task<PagedResult<AnnouncementListItemDto>> GetListAsync(AnnouncementFilter filter, CancellationToken ct = default);
    Task<AnnouncementDetailDto> GetAsync(long id, CancellationToken ct = default);
    Task<AnnouncementDetailDto> CreateAsync(CreateAnnouncementRequest request, CancellationToken ct = default);
    Task<AnnouncementDetailDto> UpdateAsync(long id, CreateAnnouncementRequest request, CancellationToken ct = default);
    Task DeleteAsync(long id, CancellationToken ct = default);
    Task MarkReadAsync(long id, CancellationToken ct = default);
    Task<IReadOnlyList<AnnouncementListItemDto>> GetPortalAnnouncementsAsync(CancellationToken ct = default);
}

public class AnnouncementService : IAnnouncementService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public AnnouncementService(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }

    public async Task<PagedResult<AnnouncementListItemDto>> GetListAsync(AnnouncementFilter f, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(f.SiteId, _user);
        var q = _db.Announcements.AsNoTracking().Where(a => a.SiteId == siteId);
        if (f.IsPublished.HasValue) q = q.Where(a => a.IsPublished == f.IsPublished);
        if (f.Type.HasValue) q = q.Where(a => a.Type == f.Type);
        if (!f.IncludeExpired) q = q.Where(a => a.ExpireDate == null || a.ExpireDate > DateTime.UtcNow);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim().ToLower();
            q = q.Where(a => a.Title.ToLower().Contains(s) || a.Content.ToLower().Contains(s));
        }
        q = q.OrderByDescending(a => a.IsPinned).ThenByDescending(a => a.PublishDate);
        var total = await q.CountAsync(ct);
        var items = await q.Skip(f.Skip).Take(f.PageSize).Select(a => new AnnouncementListItemDto(
            a.AnnouncementId, a.Title, a.Type.ToString(), a.Target.ToString(), a.PublishDate, a.ExpireDate,
            a.IsPublished, a.IsPinned, a.Reads.Count, _db.Villas.Count(v => v.SiteId == a.SiteId && !v.IsDeleted))).ToListAsync(ct);
        return new PagedResult<AnnouncementListItemDto> { Items = items, Page = f.Page, PageSize = f.PageSize, TotalCount = total };
    }

    public async Task<AnnouncementDetailDto> GetAsync(long id, CancellationToken ct = default)
    {
        var a = await _db.Announcements.AsNoTracking().Include(x => x.Reads).FirstOrDefaultAsync(x => x.AnnouncementId == id, ct)
                ?? throw AppException.NotFound("Duyuru bulunamadı.");
        EnsureSite(a.SiteId);
        var isRead = _user.UserId is not null && a.Reads.Any(r => r.UserId == _user.UserId);
        return new AnnouncementDetailDto(a.AnnouncementId, a.Title, a.Content, a.Type.ToString(), a.Target.ToString(),
            a.BlockIds, a.VillaIds, a.PublishDate, a.ExpireDate, a.IsPublished, a.IsPinned, a.AttachmentPath,
            a.Reads.Count, isRead, a.CreatedDate);
    }

    public async Task<AnnouncementDetailDto> CreateAsync(CreateAnnouncementRequest r, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(r.Title) || string.IsNullOrWhiteSpace(r.Content))
            throw new AppException("Başlık ve içerik zorunludur.");
        var siteId = Scope.SiteId(null, _user);
        var a = new Announcement
        {
            SiteId = siteId, Title = r.Title.Trim(), Content = r.Content.Trim(), Type = r.Type, Target = r.Target,
            BlockIds = r.BlockIds, VillaIds = r.VillaIds, PublishDate = r.PublishDate ?? DateTime.UtcNow,
            ExpireDate = r.ExpireDate, IsPublished = r.IsPublished, IsPinned = r.IsPinned,
            CreatedByUserId = _user.UserId, CreatedUserId = _user.UserId
        };
        _db.Announcements.Add(a);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(a.AnnouncementId, ct);
    }

    public async Task<AnnouncementDetailDto> UpdateAsync(long id, CreateAnnouncementRequest r, CancellationToken ct = default)
    {
        var a = await _db.Announcements.FirstOrDefaultAsync(x => x.AnnouncementId == id, ct) ?? throw AppException.NotFound("Duyuru bulunamadı.");
        EnsureSite(a.SiteId);
        a.Title = r.Title.Trim();
        a.Content = r.Content.Trim();
        a.Type = r.Type;
        a.Target = r.Target;
        a.BlockIds = r.BlockIds;
        a.VillaIds = r.VillaIds;
        a.PublishDate = r.PublishDate ?? a.PublishDate;
        a.ExpireDate = r.ExpireDate;
        a.IsPublished = r.IsPublished;
        a.IsPinned = r.IsPinned;
        a.UpdatedDate = DateTime.UtcNow;
        a.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        var a = await _db.Announcements.FirstOrDefaultAsync(x => x.AnnouncementId == id, ct) ?? throw AppException.NotFound("Duyuru bulunamadı.");
        EnsureSite(a.SiteId);
        a.IsDeleted = true;
        await _db.SaveChangesAsync(ct);
    }

    public async Task MarkReadAsync(long id, CancellationToken ct = default)
    {
        var userId = _user.UserId ?? throw new AppException("Oturum bulunamadı.", 401);
        var a = await _db.Announcements.FirstOrDefaultAsync(x => x.AnnouncementId == id, ct) ?? throw AppException.NotFound("Duyuru bulunamadı.");
        EnsureSite(a.SiteId);
        if (!await _db.AnnouncementReads.AnyAsync(r => r.AnnouncementId == id && r.UserId == userId, ct))
        {
            _db.AnnouncementReads.Add(new AnnouncementRead { AnnouncementId = id, UserId = userId });
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task<IReadOnlyList<AnnouncementListItemDto>> GetPortalAnnouncementsAsync(CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var q = _db.Announcements.AsNoTracking().Where(a => a.SiteId == siteId && a.IsPublished &&
            (a.ExpireDate == null || a.ExpireDate > DateTime.UtcNow));
        if (_user.VillaId is > 0)
        {
            var villaId = _user.VillaId.Value;
            q = q.Where(a => a.Target == AnnouncementTarget.All || a.Target == AnnouncementTarget.Owners ||
                a.Target == AnnouncementTarget.Tenants ||
                (a.VillaIds != null && a.VillaIds.Contains(villaId.ToString())));
        }
        return await q.OrderByDescending(a => a.IsPinned).ThenByDescending(a => a.PublishDate).Take(50)
            .Select(a => new AnnouncementListItemDto(a.AnnouncementId, a.Title, a.Type.ToString(), a.Target.ToString(),
                a.PublishDate, a.ExpireDate, a.IsPublished, a.IsPinned, a.Reads.Count, 0)).ToListAsync(ct);
    }

    private void EnsureSite(long siteId)
    {
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && _user.SiteId != siteId)
            throw AppException.Forbidden("Bu siteye erişim yetkiniz yok.");
    }
}
