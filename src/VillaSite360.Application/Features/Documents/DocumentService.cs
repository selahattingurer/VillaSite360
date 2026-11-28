using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Entities;

namespace VillaSite360.Application.Features.Documents;

public interface IFileStorage
{
    Task<string> SaveAsync(Stream stream, string fileName, string contentType, CancellationToken ct = default);
    Stream OpenRead(string storedName);
    void Delete(string storedName);
    string GetPhysicalPath(string storedName);
}

public record DocumentDto(long DocumentId, string Title, string FileName, string ContentType, long SizeBytes,
    long? VillaId, string? VillaNo, long? FolderId, string? FolderName, string? Description, DateTime CreatedDate);
public record DocumentFolderDto(long DocumentFolderId, string Name, long? ParentFolderId, int DocumentCount);
public record CreateFolderRequest(string Name, long? ParentFolderId);

public interface IDocumentService
{
    Task<IReadOnlyList<DocumentFolderDto>> GetFoldersAsync(long? siteId, CancellationToken ct = default);
    Task<DocumentFolderDto> CreateFolderAsync(CreateFolderRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<DocumentDto>> GetDocumentsAsync(long? siteId, long? folderId, long? villaId, string? search, CancellationToken ct = default);
    Task<DocumentDto> UploadAsync(Stream stream, string fileName, string contentType, long size, string title,
        long? folderId, long? villaId, string? description, CancellationToken ct = default);
    Task<(Stream Stream, string FileName, string ContentType)> DownloadAsync(long id, CancellationToken ct = default);
    Task DeleteAsync(long id, CancellationToken ct = default);
}

public class DocumentService : IDocumentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IFileStorage _storage;

    public DocumentService(IApplicationDbContext db, ICurrentUser user, IFileStorage storage)
    { _db = db; _user = user; _storage = storage; }

    public async Task<IReadOnlyList<DocumentFolderDto>> GetFoldersAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        return await _db.DocumentFolders.AsNoTracking().Where(f => f.SiteId == resolved).OrderBy(f => f.Name)
            .Select(f => new DocumentFolderDto(f.DocumentFolderId, f.Name, f.ParentFolderId, f.Documents.Count)).ToListAsync(ct);
    }

    public async Task<DocumentFolderDto> CreateFolderAsync(CreateFolderRequest r, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) throw new AppException("Klasör adı zorunludur.");
        var siteId = Scope.SiteId(null, _user);
        var folder = new DocumentFolder
        {
            SiteId = siteId, Name = r.Name.Trim(), ParentFolderId = r.ParentFolderId, CreatedUserId = _user.UserId
        };
        _db.DocumentFolders.Add(folder);
        await _db.SaveChangesAsync(ct);
        return new DocumentFolderDto(folder.DocumentFolderId, folder.Name, folder.ParentFolderId, 0);
    }

    public async Task<IReadOnlyList<DocumentDto>> GetDocumentsAsync(long? siteId, long? folderId, long? villaId, string? search, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var q = _db.Documents.AsNoTracking().Where(d => d.SiteId == resolved);
        if (folderId is > 0) q = q.Where(d => d.DocumentFolderId == folderId);
        if (villaId is > 0) q = q.Where(d => d.VillaId == villaId);
        if (_user.VillaId is > 0) q = q.Where(d => d.VillaId == null || d.VillaId == _user.VillaId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(d => d.Title.ToLower().Contains(s) || d.FileName.ToLower().Contains(s));
        }
        return await q.OrderByDescending(d => d.CreatedDate).Take(300).Select(d => new DocumentDto(
            d.DocumentId, d.Title, d.FileName, d.ContentType, d.SizeBytes, d.VillaId, d.Villa!.VillaNo,
            d.DocumentFolderId, d.Folder!.Name, d.Description, d.CreatedDate)).ToListAsync(ct);
    }

    public async Task<DocumentDto> UploadAsync(Stream stream, string fileName, string contentType, long size, string title,
        long? folderId, long? villaId, string? description, CancellationToken ct = default)
    {
        if (size <= 0) throw new AppException("Dosya içeriği boş.");
        if (size > 25 * 1024 * 1024) throw new AppException("Dosya boyutu 25 MB'ı aşamaz.");
        var allowed = new[] { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".jpeg", ".png", ".txt", ".csv", ".zip" };
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (!allowed.Contains(ext)) throw new AppException("Bu dosya türüne izin verilmiyor.");

        var siteId = Scope.SiteId(null, _user);
        var stored = await _storage.SaveAsync(stream, fileName, contentType, ct);

        var doc = new Document
        {
            SiteId = siteId, DocumentFolderId = folderId, VillaId = villaId,
            Title = string.IsNullOrWhiteSpace(title) ? Path.GetFileNameWithoutExtension(fileName) : title,
            FileName = Path.GetFileName(fileName), StoredName = stored, ContentType = contentType, SizeBytes = size,
            Description = description, UploadedByUserId = _user.UserId, CreatedUserId = _user.UserId
        };
        _db.Documents.Add(doc);
        await _db.SaveChangesAsync(ct);
        return new DocumentDto(doc.DocumentId, doc.Title, doc.FileName, doc.ContentType, doc.SizeBytes,
            doc.VillaId, null, doc.DocumentFolderId, null, doc.Description, doc.CreatedDate);
    }

    public async Task<(Stream Stream, string FileName, string ContentType)> DownloadAsync(long id, CancellationToken ct = default)
    {
        var doc = await _db.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.DocumentId == id, ct)
                  ?? throw AppException.NotFound("Doküman bulunamadı.");
        EnsureSite(doc.SiteId);
        return (_storage.OpenRead(doc.StoredName), doc.FileName, doc.ContentType);
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        var doc = await _db.Documents.FirstOrDefaultAsync(d => d.DocumentId == id, ct) ?? throw AppException.NotFound("Doküman bulunamadı.");
        EnsureSite(doc.SiteId);
        doc.IsDeleted = true;
        await _db.SaveChangesAsync(ct);
        try { _storage.Delete(doc.StoredName); } catch { /* dosya zaten yoksa yoksay */ }
    }

    private void EnsureSite(long siteId)
    {
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && _user.SiteId != siteId)
            throw AppException.Forbidden("Bu siteye erişim yetkiniz yok.");
    }
}
