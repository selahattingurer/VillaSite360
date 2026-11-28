using Microsoft.Extensions.Hosting;
using VillaSite360.Application.Features.Documents;

namespace VillaSite360.Infrastructure.Storage;

/// <summary>Yerel disk tabanlı doküman deposu. IFileStorage arayüzü sayesinde S3/Azure'a taşınabilir.</summary>
public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IHostEnvironment environment, string? root = null)
    {
        _root = root ?? Path.Combine(environment.ContentRootPath, "Storage", "documents");
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Stream stream, string fileName, string contentType, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(fileName);
        var folder = DateTime.UtcNow.ToString("yyyy-MM");
        var dir = Path.Combine(_root, folder);
        Directory.CreateDirectory(dir);

        var stored = Path.Combine(folder, $"{Guid.NewGuid():N}{ext}").Replace('\\', '/');
        var full = Path.Combine(_root, stored);
        await using var fs = new FileStream(full, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await stream.CopyToAsync(fs, ct);
        return stored;
    }

    public Stream OpenRead(string storedName)
    {
        var full = GetPhysicalPath(storedName);
        if (!File.Exists(full)) throw new FileNotFoundException("Dosya depoda bulunamadı.", full);
        return new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    public void Delete(string storedName)
    {
        var full = GetPhysicalPath(storedName);
        if (File.Exists(full)) File.Delete(full);
    }

    public string GetPhysicalPath(string storedName)
    {
        var normalized = storedName.Replace('/', Path.DirectorySeparatorChar);
        var full = Path.GetFullPath(Path.Combine(_root, normalized));
        if (!full.StartsWith(_root, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Geçersiz dosya yolu.");
        return full;
    }
}
