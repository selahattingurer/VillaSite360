using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Entities;

namespace VillaSite360.Application.Features.SiteMap;

public class SitePlanObjectRequest
{
    public string? Name { get; set; }
    public string ObjectType { get; set; } = "CommonArea";
    public double Width { get; set; } = 150;
    public double Height { get; set; } = 90;
    public double Rotation { get; set; }
    public string? Color { get; set; }
    public string? Notes { get; set; }
    public double? X { get; set; }
    public double? Y { get; set; }
}

public class MoveSitePlanObjectRequest
{
    public double X { get; set; }
    public double Y { get; set; }
    public double? Width { get; set; }
    public double? Height { get; set; }
    public double? Rotation { get; set; }
}

public class BlockLayoutSpec
{
    public string Name { get; set; } = string.Empty;
    public int Buildings { get; set; } = 1;
}

public class GenerateSiteLayoutRequest
{
    public int UnitsPerBuilding { get; set; } = 7;
    public int Columns { get; set; } = 4;
    public List<BlockLayoutSpec> Blocks { get; set; } = new();
    public bool ResetObjects { get; set; }
    public bool IncludeDefaults { get; set; } = true;
}

public interface ISiteMapDesignerService
{
    Task<SitePlanObjectDto> CreateObjectAsync(SitePlanObjectRequest request, CancellationToken ct = default);
    Task<SitePlanObjectDto> UpdateObjectAsync(long objectId, SitePlanObjectRequest request, CancellationToken ct = default);
    Task<SitePlanObjectDto> MoveObjectAsync(long objectId, MoveSitePlanObjectRequest request, CancellationToken ct = default);
    Task DeleteObjectAsync(long objectId, CancellationToken ct = default);
    Task<SiteMapDto> GenerateLayoutAsync(GenerateSiteLayoutRequest request, CancellationToken ct = default);
}

/// <summary>Parametrik yerleşim kurulumu ve ortak alan (tesis) yönetimi.</summary>
public class SiteMapDesignerService : ISiteMapDesignerService
{
    private static readonly (string Type, string Name, string Color, double Width, double Height)[] AmenityCatalog =
    {
        ("Pool", "Havuz", "#0ea5e9", 190, 100),
        ("Market", "Market", "#f59e0b", 150, 80),
        ("Clubhouse", "Sosyal Tesis", "#8b5cf6", 180, 90),
        ("Playground", "Çocuk Parkı", "#22c55e", 160, 90),
        ("Parking", "Otopark", "#64748b", 190, 100),
        ("Security", "Güvenlik Kulübesi", "#ef4444", 120, 70),
        ("Sports", "Spor Alanı", "#14b8a6", 170, 90),
        ("Garden", "Hobi Bahçesi", "#84cc16", 140, 80),
    };

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;
    private readonly ISiteMapService _siteMap;

    public SiteMapDesignerService(IApplicationDbContext db, ICurrentUser user, ISiteMapService siteMap)
    {
        _db = db;
        _user = user;
        _siteMap = siteMap;
    }

    // ---------------- OBJECT CRUD ----------------
    public async Task<SitePlanObjectDto> CreateObjectAsync(SitePlanObjectRequest r, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var plan = await GetPlanAsync(siteId, ct);
        var color = string.IsNullOrWhiteSpace(r.Color) ? DefaultColor(r.ObjectType) : r.Color;
        var name = string.IsNullOrWhiteSpace(r.Name) ? DefaultName(r.ObjectType) : r.Name.Trim();

        var count = await _db.SitePlanObjects.CountAsync(o => o.SitePlanId == plan.SitePlanId, ct);
        var x = r.X ?? 36 + (count % 5) * 245;
        var y = r.Y ?? plan.Height - 300 + (count / 5) * 115;

        var entity = new SitePlanObject
        {
            SiteId = siteId, SitePlanId = plan.SitePlanId, Name = name, ObjectType = r.ObjectType,
            Width = Clamp(r.Width, 40, 600), Height = Clamp(r.Height, 30, 400), Rotation = r.Rotation,
            Color = color, Notes = r.Notes, X = Math.Max(0, x), Y = Math.Max(0, y), SortOrder = count,
            CreatedUserId = _user.UserId
        };
        _db.SitePlanObjects.Add(entity);

        var bottom = entity.Y + entity.Height + 30;
        if (bottom > plan.Height) plan.Height = (int)Math.Ceiling(bottom);
        await _db.SaveChangesAsync(ct);

        return Map(entity);
    }

    public async Task<SitePlanObjectDto> UpdateObjectAsync(long objectId, SitePlanObjectRequest r, CancellationToken ct = default)
    {
        var entity = await _db.SitePlanObjects.FirstOrDefaultAsync(o => o.SitePlanObjectId == objectId, ct)
                     ?? throw AppException.NotFound("Ortak alan kaydı bulunamadı.");
        EnsureSite(entity.SiteId);

        if (!string.IsNullOrWhiteSpace(r.Name)) entity.Name = r.Name.Trim();
        if (!string.IsNullOrWhiteSpace(r.ObjectType)) entity.ObjectType = r.ObjectType;
        entity.Width = Clamp(r.Width, 40, 600);
        entity.Height = Clamp(r.Height, 30, 400);
        entity.Rotation = r.Rotation;
        entity.Color = string.IsNullOrWhiteSpace(r.Color) ? DefaultColor(entity.ObjectType) : r.Color;
        entity.Notes = r.Notes;
        entity.UpdatedDate = DateTime.UtcNow;
        entity.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<SitePlanObjectDto> MoveObjectAsync(long objectId, MoveSitePlanObjectRequest r, CancellationToken ct = default)
    {
        var entity = await _db.SitePlanObjects.FirstOrDefaultAsync(o => o.SitePlanObjectId == objectId, ct)
                     ?? throw AppException.NotFound("Ortak alan kaydı bulunamadı.");
        EnsureSite(entity.SiteId);

        var plan = await _db.SitePlans.FirstAsync(p => p.SitePlanId == entity.SitePlanId, ct);
        entity.X = Math.Clamp(r.X, 0, Math.Max(0, plan.Width - 40));
        entity.Y = Math.Clamp(r.Y, 0, Math.Max(0, plan.Height - 30));
        if (r.Width.HasValue) entity.Width = Clamp(r.Width.Value, 40, 600);
        if (r.Height.HasValue) entity.Height = Clamp(r.Height.Value, 30, 400);
        if (r.Rotation.HasValue) entity.Rotation = r.Rotation.Value;
        entity.UpdatedDate = DateTime.UtcNow;
        entity.UpdatedUserId = _user.UserId;

        var right = entity.X + entity.Width + 30;
        var bottom = entity.Y + entity.Height + 30;
        if (right > plan.Width) plan.Width = (int)Math.Ceiling(right);
        if (bottom > plan.Height) plan.Height = (int)Math.Ceiling(bottom);
        await _db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task DeleteObjectAsync(long objectId, CancellationToken ct = default)
    {
        var entity = await _db.SitePlanObjects.FirstOrDefaultAsync(o => o.SitePlanObjectId == objectId, ct)
                     ?? throw AppException.NotFound("Ortak alan kaydı bulunamadı.");
        EnsureSite(entity.SiteId);
        entity.IsDeleted = true;
        entity.UpdatedDate = DateTime.UtcNow;
        entity.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);
    }

    // ---------------- PARAMETRIC LAYOUT ----------------
    public async Task<SiteMapDto> GenerateLayoutAsync(GenerateSiteLayoutRequest r, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var plan = await GetPlanAsync(siteId, ct);
        var specs = (r.Blocks ?? new List<BlockLayoutSpec>()).Where(b => b.Buildings > 0).ToList();
        if (specs.Count == 0) throw new AppException("En az bir blok ve bina sayısı girilmelidir.");
        if (specs.Count > 26) throw new AppException("En fazla 26 blok tanımlanabilir.");

        var unitsPerBuilding = Math.Clamp(r.UnitsPerBuilding, 1, 20);
        var columns = Math.Clamp(r.Columns, 1, 8);

        await using var tx = await _db.BeginTransactionAsync(ct);
        try
        {
            // eski sıraları kaldır
            var oldRows = await _db.SitePlanRows.Where(x => x.SitePlanId == plan.SitePlanId)
                .Include(x => x.Units).ToListAsync(ct);
            foreach (var row in oldRows)
            {
                foreach (var unit in row.Units)
                {
                    unit.IsDeleted = true;
                    unit.VillaId = null;
                    unit.Label = null;
                }
                row.IsDeleted = true;
            }

            if (r.ResetObjects)
            {
                var oldObjects = await _db.SitePlanObjects.Where(o => o.SitePlanId == plan.SitePlanId).ToListAsync(ct);
                foreach (var obj in oldObjects) obj.IsDeleted = true;
            }
            await _db.SaveChangesAsync(ct);

            // blokları çöz / oluştur
            var siteBlocks = await _db.Blocks.Where(b => b.SiteId == siteId).ToListAsync(ct);
            var resolved = new List<(Block Block, int Buildings)>();
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < specs.Count; i++)
            {
                var spec = specs[i];
                var name = string.IsNullOrWhiteSpace(spec.Name) ? DefaultBlockName(i) : spec.Name.Trim();
                if (!usedNames.Add(name)) name = $"{name} {i + 1}";
                var block = siteBlocks.FirstOrDefault(b => string.Equals(b.Name, name, StringComparison.OrdinalIgnoreCase));
                if (block is null)
                {
                    block = new Block { SiteId = siteId, Name = name, CreatedUserId = _user.UserId };
                    _db.Blocks.Add(block);
                    await _db.SaveChangesAsync(ct);
                    siteBlocks.Add(block);
                }
                resolved.Add((block, Math.Clamp(spec.Buildings, 1, 30)));
            }

            var villas = await _db.Villas.AsNoTracking().Where(v => v.SiteId == siteId)
                .OrderBy(v => v.VillaNo).ToListAsync(ct);
            var villaPools = resolved.ToDictionary(x => x.Block.BlockId,
                x => villas.Where(v => v.BlockId == x.Block.BlockId).OrderBy(v => v.VillaNo).ToList());

            var planWidth = Math.Max(1300, (int)(unitsPerBuilding * SiteMapLayout.DefaultUnitWidth + 80));
            plan.Width = planWidth;

            var rows = new List<SitePlanRow>();
            var rowVillas = new List<List<Villa>>();
            foreach (var (block, buildings) in resolved)
            {
                var pool = villaPools[block.BlockId];
                var cursor = 0;
                for (var b = 1; b <= buildings; b++)
                {
                    var remaining = pool.Count - cursor;
                    var unitCount = remaining > 0 ? Math.Min(unitsPerBuilding, remaining) : unitsPerBuilding;
                    var row = new SitePlanRow
                    {
                        SiteId = siteId, SitePlanId = plan.SitePlanId, BlockId = block.BlockId,
                        Name = $"{block.Name} · {b}. Bina", UnitCount = unitCount,
                        UnitWidth = SiteMapLayout.DefaultUnitWidth, UnitDepth = SiteMapLayout.DefaultUnitDepth,
                        SortOrder = rows.Count, CreatedUserId = _user.UserId
                    };
                    var assigned = new List<Villa>();
                    while (assigned.Count < unitCount && cursor < pool.Count)
                        assigned.Add(pool[cursor++]);
                    rows.Add(row);
                    rowVillas.Add(assigned);
                }
            }

            for (var i = 0; i < rows.Count; i++)
            {
                var slot = SiteMapLayout.SlotAt(i, planWidth, unitsPerBuilding, SiteMapLayout.DefaultUnitWidth,
                    SiteMapLayout.DefaultUnitDepth, columns);
                rows[i].X = slot.X;
                rows[i].Y = slot.Y;
                rows[i].Rotation = slot.Rotation;
            }

            _db.SitePlanRows.AddRange(rows);
            await _db.SaveChangesAsync(ct);

            var units = new List<SitePlanUnit>();
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var assigned = rowVillas[i];
                for (var seq = 1; seq <= row.UnitCount; seq++)
                {
                    var villa = seq <= assigned.Count ? assigned[seq - 1] : null;
                    units.Add(new SitePlanUnit
                    {
                        SiteId = siteId, SitePlanRowId = row.SitePlanRowId, Sequence = seq,
                        VillaId = villa?.VillaId, Label = villa?.VillaNo, CreatedUserId = _user.UserId
                    });
                }
            }
            _db.SitePlanUnits.AddRange(units);

            var rowsHeight = SiteMapLayout.RequiredHeight(rows.Count, planWidth, unitsPerBuilding,
                SiteMapLayout.DefaultUnitDepth, SiteMapLayout.DefaultUnitWidth, 1160, columns);
            plan.Height = rowsHeight + 320;

            // Eski ortak alanlar yeni binaların altında kalıyorsa alt şeride taşı
            var existingObjects = await _db.SitePlanObjects.Where(o => o.SitePlanId == plan.SitePlanId).ToListAsync(ct);
            var objectSlot = 0;
            foreach (var obj in existingObjects)
            {
                if (obj.Y < rowsHeight + 20)
                {
                    obj.X = 36 + (objectSlot % 5) * 245;
                    obj.Y = plan.Height - 300 + (objectSlot / 5) * 115;
                    obj.UpdatedDate = DateTime.UtcNow;
                }
                objectSlot++;
            }
            await _db.SaveChangesAsync(ct);

            if (r.IncludeDefaults)
            {
                var existingTypes = await _db.SitePlanObjects
                    .Where(o => o.SitePlanId == plan.SitePlanId && !o.IsDeleted)
                    .Select(o => o.ObjectType).ToListAsync(ct);
                var missing = AmenityCatalog.Where(a => !existingTypes.Contains(a.Type)).ToList();
                var index = existingTypes.Count;
                foreach (var amenity in missing)
                {
                    _db.SitePlanObjects.Add(new SitePlanObject
                    {
                        SiteId = siteId, SitePlanId = plan.SitePlanId, Name = amenity.Name, ObjectType = amenity.Type,
                        Width = amenity.Width, Height = amenity.Height, Color = amenity.Color,
                        X = 36 + (index % 5) * 245, Y = plan.Height - 300 + (index / 5) * 115,
                        SortOrder = index, CreatedUserId = _user.UserId
                    });
                    index++;
                }
            }

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }

        return await _siteMap.GetAsync(siteId, ct);
    }

    // ---------------- HELPERS ----------------
    private async Task<SitePlan> GetPlanAsync(long siteId, CancellationToken ct)
    {
        var plan = await _db.SitePlans.FirstOrDefaultAsync(p => p.SiteId == siteId, ct);
        if (plan is not null) return plan;
        plan = new SitePlan
        {
            SiteId = siteId, Width = 1300, Height = 1160,
            BackgroundMode = "Schematic", ShowUnitLabels = true, CreatedUserId = _user.UserId
        };
        _db.SitePlans.Add(plan);
        await _db.SaveChangesAsync(ct);
        return plan;
    }

    private static SitePlanObjectDto Map(SitePlanObject o)
        => new(o.SitePlanObjectId, o.Name, o.ObjectType, o.X, o.Y, o.Width, o.Height, o.Rotation, o.Color, o.Notes);

    private static string DefaultBlockName(int index)
        => index < 26 ? $"{(char)('A' + index)} Blok" : $"{index + 1}. Blok";

    private static string DefaultName(string type)
        => AmenityCatalog.FirstOrDefault(a => a.Type == type).Name ?? "Ortak Alan";

    private static string DefaultColor(string type)
        => AmenityCatalog.FirstOrDefault(a => a.Type == type).Color ?? "#0f766e";

    private static double Clamp(double value, double min, double max) => Math.Clamp(value, min, max);

    private void EnsureSite(long siteId)
    {
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && _user.SiteId != siteId)
            throw AppException.Forbidden("Bu siteye erişim yetkiniz yok.");
    }
}
