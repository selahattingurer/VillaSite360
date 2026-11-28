using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Entities;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Application.Features.Tickets;

public class TicketFilter : PageRequest
{
    public long? SiteId { get; set; }
    public TicketStatus? Status { get; set; }
    public TicketPriority? Priority { get; set; }
    public long? CategoryId { get; set; }
    public long? VillaId { get; set; }
    public long? AssignedEmployeeId { get; set; }
    public string? Search { get; set; }
}

public record TicketCategoryDto(long TicketCategoryId, string Name, string? Color);
public record TicketListItemDto(long TicketId, string TicketNo, string Title, string CategoryName, string? VillaNo,
    string Status, string Priority, DateTime OpenDate, string? AssignedEmployee, int AgeDays);
public record TicketHistoryDto(long TicketHistoryId, string Action, string? OldStatus, string? NewStatus,
    string? Note, DateTime CreatedDate);
public record TicketDetailDto(long TicketId, string TicketNo, string Title, string Description, long TicketCategoryId,
    string CategoryName, long? VillaId, string? VillaNo, string Status, string Priority, DateTime OpenDate,
    DateTime? ClosedDate, long? AssignedEmployeeId, string? AssignedEmployeeName, int? SatisfactionRating,
    string? SatisfactionComment, IReadOnlyList<TicketHistoryDto> History);
public record CreateTicketRequest(string Title, string Description, long TicketCategoryId, TicketPriority Priority = TicketPriority.Normal,
    long? VillaId = null, long? AssignedEmployeeId = null);
public record AssignTicketRequest(long EmployeeId, string? Note);
public record ChangeTicketStatusRequest(TicketStatus Status, string? Note);
public record RateTicketRequest(int Rating, string? Comment);
public record TicketStatsDto(int Open, int Assigned, int InProgress, int Completed, int Cancelled, int Total);

public interface ITicketService
{
    Task<IReadOnlyList<TicketCategoryDto>> GetCategoriesAsync(long? siteId, CancellationToken ct = default);
    Task<PagedResult<TicketListItemDto>> GetListAsync(TicketFilter filter, CancellationToken ct = default);
    Task<TicketDetailDto> GetAsync(long id, CancellationToken ct = default);
    Task<TicketDetailDto> CreateAsync(CreateTicketRequest request, CancellationToken ct = default);
    Task<TicketDetailDto> AssignAsync(long id, AssignTicketRequest request, CancellationToken ct = default);
    Task<TicketDetailDto> ChangeStatusAsync(long id, ChangeTicketStatusRequest request, CancellationToken ct = default);
    Task<TicketDetailDto> RateAsync(long id, RateTicketRequest request, CancellationToken ct = default);
    Task<TicketStatsDto> GetStatsAsync(long? siteId, CancellationToken ct = default);
}

public class TicketService : ITicketService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public TicketService(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }

    public async Task<IReadOnlyList<TicketCategoryDto>> GetCategoriesAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        return await _db.TicketCategories.AsNoTracking().Where(c => c.SiteId == resolved && c.IsActive)
            .OrderBy(c => c.Name).Select(c => new TicketCategoryDto(c.TicketCategoryId, c.Name, c.Color)).ToListAsync(ct);
    }

    public async Task<PagedResult<TicketListItemDto>> GetListAsync(TicketFilter f, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(f.SiteId, _user);
        var q = _db.Tickets.AsNoTracking().Where(t => t.SiteId == siteId);
        if (_user.VillaId is > 0) q = q.Where(t => t.VillaId == _user.VillaId);
        if (f.Status.HasValue) q = q.Where(t => t.Status == f.Status);
        if (f.Priority.HasValue) q = q.Where(t => t.Priority == f.Priority);
        if (f.CategoryId is > 0) q = q.Where(t => t.TicketCategoryId == f.CategoryId);
        if (f.VillaId is > 0) q = q.Where(t => t.VillaId == f.VillaId);
        if (f.AssignedEmployeeId is > 0) q = q.Where(t => t.AssignedEmployeeId == f.AssignedEmployeeId);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim().ToLower();
            q = q.Where(t => t.Title.ToLower().Contains(s) || t.TicketNo.ToLower().Contains(s)
                || t.Description.ToLower().Contains(s) || t.Villa!.VillaNo.ToLower().Contains(s));
        }
        q = q.OrderByDescending(t => t.OpenDate);
        var total = await q.CountAsync(ct);
        var items = await q.Skip(f.Skip).Take(f.PageSize).Select(t => new TicketListItemDto(
            t.TicketId, t.TicketNo, t.Title, t.Category!.Name, t.Villa!.VillaNo, t.Status.ToString(),
            t.Priority.ToString(), t.OpenDate, t.AssignedEmployee!.FirstName + " " + t.AssignedEmployee.LastName,
            (DateTime.UtcNow - t.OpenDate).Days)).ToListAsync(ct);
        return new PagedResult<TicketListItemDto> { Items = items, Page = f.Page, PageSize = f.PageSize, TotalCount = total };
    }

    public async Task<TicketDetailDto> GetAsync(long id, CancellationToken ct = default)
    {
        var t = await _db.Tickets.AsNoTracking().Include(x => x.Category).Include(x => x.Villa)
            .Include(x => x.AssignedEmployee).Include(x => x.History)
            .FirstOrDefaultAsync(x => x.TicketId == id, ct) ?? throw AppException.NotFound("Talep bulunamadı.");
        EnsureSite(t.SiteId);
        if (_user.VillaId is > 0 && t.VillaId != _user.VillaId && !_user.IsSuperAdmin)
            throw AppException.Forbidden("Bu talebe erişim yetkiniz yok.");

        return new TicketDetailDto(t.TicketId, t.TicketNo, t.Title, t.Description, t.TicketCategoryId,
            t.Category?.Name ?? "", t.VillaId, t.Villa?.VillaNo, t.Status.ToString(), t.Priority.ToString(),
            t.OpenDate, t.ClosedDate, t.AssignedEmployeeId, t.AssignedEmployee?.FullName, t.SatisfactionRating,
            t.SatisfactionComment,
            t.History.OrderByDescending(h => h.CreatedDate).Select(h => new TicketHistoryDto(h.TicketHistoryId, h.Action,
                h.OldStatus?.ToString(), h.NewStatus?.ToString(), h.Note, h.CreatedDate)).ToList());
    }

    public async Task<TicketDetailDto> CreateAsync(CreateTicketRequest r, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(r.Title)) throw new AppException("Talep başlığı zorunludur.");
        var siteId = Scope.SiteId(null, _user);
        var category = await _db.TicketCategories.FirstOrDefaultAsync(c => c.TicketCategoryId == r.TicketCategoryId, ct)
                       ?? throw AppException.NotFound("Talep kategorisi bulunamadı.");

        var count = await _db.Tickets.CountAsync(t => t.SiteId == siteId, ct);
        var ticket = new Ticket
        {
            SiteId = siteId, VillaId = r.VillaId ?? _user.VillaId, TicketCategoryId = r.TicketCategoryId,
            TicketNo = $"TAL-{DateTime.UtcNow:yyyy}-{count + 1:00000}", Title = r.Title.Trim(), Description = r.Description,
            Priority = r.Priority, Status = r.AssignedEmployeeId is > 0 ? TicketStatus.Assigned : TicketStatus.Open,
            AssignedEmployeeId = r.AssignedEmployeeId, CreatedByUserId = _user.UserId, OpenDate = DateTime.UtcNow,
            CreatedUserId = _user.UserId
        };
        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync(ct);

        _db.TicketHistories.Add(new TicketHistory
        {
            SiteId = siteId, TicketId = ticket.TicketId, Action = "Oluşturuldu",
            NewStatus = ticket.Status, Note = $"Talep {category.Name} kategorisinde açıldı.", UserId = _user.UserId
        });
        await _db.SaveChangesAsync(ct);
        return await GetAsync(ticket.TicketId, ct);
    }

    public async Task<TicketDetailDto> AssignAsync(long id, AssignTicketRequest r, CancellationToken ct = default)
    {
        var t = await _db.Tickets.FirstOrDefaultAsync(x => x.TicketId == id, ct) ?? throw AppException.NotFound("Talep bulunamadı.");
        EnsureSite(t.SiteId);
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.EmployeeId == r.EmployeeId, ct)
                       ?? throw AppException.NotFound("Personel bulunamadı.");

        var old = t.Status;
        t.AssignedEmployeeId = r.EmployeeId;
        if (t.Status is TicketStatus.Open) t.Status = TicketStatus.Assigned;
        t.UpdatedDate = DateTime.UtcNow;
        t.UpdatedUserId = _user.UserId;

        _db.TicketHistories.Add(new TicketHistory
        {
            SiteId = t.SiteId, TicketId = t.TicketId, Action = "Atama yapıldı", OldStatus = old, NewStatus = t.Status,
            Note = $"{employee.FullName} atandı. {r.Note}".Trim(), UserId = _user.UserId
        });
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<TicketDetailDto> ChangeStatusAsync(long id, ChangeTicketStatusRequest r, CancellationToken ct = default)
    {
        var t = await _db.Tickets.FirstOrDefaultAsync(x => x.TicketId == id, ct) ?? throw AppException.NotFound("Talep bulunamadı.");
        EnsureSite(t.SiteId);
        if (t.Status == r.Status) throw AppException.Conflict("Talep zaten bu durumda.");

        var old = t.Status;
        t.Status = r.Status;
        t.ClosedDate = r.Status == TicketStatus.Completed || r.Status == TicketStatus.Cancelled
            ? DateTime.UtcNow
            : null;
        t.UpdatedDate = DateTime.UtcNow;
        t.UpdatedUserId = _user.UserId;

        _db.TicketHistories.Add(new TicketHistory
        {
            SiteId = t.SiteId, TicketId = t.TicketId, Action = "Durum değişti", OldStatus = old, NewStatus = r.Status,
            Note = r.Note, UserId = _user.UserId
        });
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<TicketDetailDto> RateAsync(long id, RateTicketRequest r, CancellationToken ct = default)
    {
        if (r.Rating is < 1 or > 5) throw new AppException("Puan 1-5 arasında olmalıdır.");
        var t = await _db.Tickets.FirstOrDefaultAsync(x => x.TicketId == id, ct) ?? throw AppException.NotFound("Talep bulunamadı.");
        EnsureSite(t.SiteId);
        if (t.Status != TicketStatus.Completed) throw AppException.Conflict("Yalnızca tamamlanan talepler değerlendirilebilir.");
        t.SatisfactionRating = r.Rating;
        t.SatisfactionComment = r.Comment;
        t.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<TicketStatsDto> GetStatsAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var q = _db.Tickets.AsNoTracking().Where(t => t.SiteId == resolved);
        var counts = await q.GroupBy(t => t.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync(ct);
        int C(TicketStatus s) => counts.FirstOrDefault(x => x.Status == s)?.Count ?? 0;
        return new TicketStatsDto(C(TicketStatus.Open), C(TicketStatus.Assigned), C(TicketStatus.InProgress),
            C(TicketStatus.Completed), C(TicketStatus.Cancelled), counts.Sum(x => x.Count));
    }

    private void EnsureSite(long siteId)
    {
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && _user.SiteId != siteId)
            throw AppException.Forbidden("Bu siteye erişim yetkiniz yok.");
    }
}
