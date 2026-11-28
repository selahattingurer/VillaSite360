using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.Villas;
using VillaSite360.Domain.Entities;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Application.Features.SiteMap;

public record SiteMapPlanDto(long SitePlanId, string Name, int Width, int Height, string BackgroundMode, bool ShowUnitLabels,
    int GridSize, bool SnapToGrid, bool ShowGrid);
public record SiteMapUnitDto(long SitePlanUnitId, int Sequence, string? Label, long? VillaId, string? VillaNo,
    string? BlockName, string? OwnerNames, string? OwnerPhone, string? TenantName, decimal Balance,
    int OpenDueCount, bool IsOccupied, string? VillaStatus);
public record SiteMapRowDto(long SitePlanRowId, string Name, long? BlockId, string? BlockName, double X, double Y,
    double Rotation, double UnitWidth, double UnitDepth, int UnitCount, IReadOnlyList<SiteMapUnitDto> Units);
public record SitePlanObjectDto(long SitePlanObjectId, string Name, string ObjectType, double X, double Y,
    double Width, double Height, double Rotation, string? Color, string? Notes);
public record SiteMapVillaOptionDto(long VillaId, string VillaNo, string? BlockName, string? OwnerNames, string? OwnerPhone);
public record SiteMapStatsDto(int TotalVillas, int PlacedVillas, int UnplacedVillas, int RowCount, int UnitCount,
    int EmptyUnits, int DebtorVillas, decimal TotalBalance);
public record SiteMapDto(SiteMapPlanDto Plan, IReadOnlyList<SiteMapRowDto> Rows,
    IReadOnlyList<SiteMapVillaOptionDto> UnplacedVillas, IReadOnlyList<BlockDto> Blocks, SiteMapStatsDto Stats,
    IReadOnlyList<SitePlanObjectDto> Objects);

public class CreateSiteMapRowRequest
{
    public string Name { get; set; } = string.Empty;
    public long? BlockId { get; set; }
    public int UnitCount { get; set; } = 7;
    public double? X { get; set; }
    public double? Y { get; set; }
    public double Rotation { get; set; }
    public double UnitWidth { get; set; } = SiteMapLayout.DefaultUnitWidth;
    public double UnitDepth { get; set; } = SiteMapLayout.DefaultUnitDepth;
}

public class UpdateSiteMapRowRequest
{
    public string Name { get; set; } = string.Empty;
    public long? BlockId { get; set; }
    public int UnitCount { get; set; } = 7;
    public double Rotation { get; set; }
    public double UnitWidth { get; set; } = SiteMapLayout.DefaultUnitWidth;
    public double UnitDepth { get; set; } = SiteMapLayout.DefaultUnitDepth;
}

public class MoveSiteMapRowRequest
{
    public double X { get; set; }
    public double Y { get; set; }
    public double? Rotation { get; set; }
}

public class AssignSiteMapUnitRequest
{
    public long VillaId { get; set; }
    public string? NewVillaNo { get; set; }
}

public class AutoLayoutRequest
{
    public int UnitsPerRow { get; set; } = 7;
    public int Columns { get; set; } = 4;
}

public class UpdateSiteMapPlanRequest
{
    public string? Name { get; set; }
    public string? BackgroundMode { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public bool? ShowUnitLabels { get; set; }
    public int? GridSize { get; set; }
    public bool? SnapToGrid { get; set; }
    public bool? ShowGrid { get; set; }
}

public class SwapSiteMapRowsRequest
{
    public long OtherRowId { get; set; }
}

public interface ISiteMapService
{
    Task<SiteMapDto> GetAsync(long? siteId, CancellationToken ct = default);
    Task<SiteMapRowDto> CreateRowAsync(CreateSiteMapRowRequest request, CancellationToken ct = default);
    Task<SiteMapRowDto> UpdateRowAsync(long rowId, UpdateSiteMapRowRequest request, CancellationToken ct = default);
    Task<SiteMapRowDto> MoveRowAsync(long rowId, MoveSiteMapRowRequest request, CancellationToken ct = default);
    Task DeleteRowAsync(long rowId, CancellationToken ct = default);
    Task<SiteMapUnitDto> AssignUnitAsync(long unitId, AssignSiteMapUnitRequest request, CancellationToken ct = default);
    Task<SiteMapUnitDto> UnassignUnitAsync(long unitId, CancellationToken ct = default);
    Task<SiteMapDto> AutoLayoutAsync(AutoLayoutRequest request, CancellationToken ct = default);
    Task<SiteMapPlanDto> UpdatePlanAsync(UpdateSiteMapPlanRequest request, CancellationToken ct = default);
    Task<SiteMapDto> SwapRowsAsync(long rowId, long otherRowId, CancellationToken ct = default);
}

public class SiteMapService : ISiteMapService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public SiteMapService(IApplicationDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    // ---------------- READ ----------------
    public async Task<SiteMapDto> GetAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var plan = await EnsurePlanAsync(resolved, ct);

        var rows = await _db.SitePlanRows.AsNoTracking()
            .Where(r => r.SitePlanId == plan.SitePlanId)
            .Include(r => r.Block)
            .Include(r => r.Units).ThenInclude(u => u.Villa!).ThenInclude(v => v.Owners).ThenInclude(o => o.Owner)
            .Include(r => r.Units).ThenInclude(u => u.Villa!).ThenInclude(v => v.Tenants).ThenInclude(t => t.Tenant)
            .Include(r => r.Units).ThenInclude(u => u.Villa!).ThenInclude(v => v.Block)
            .OrderBy(r => r.SortOrder)
            .ToListAsync(ct);

        var allVillas = await _db.Villas.AsNoTracking().Where(v => v.SiteId == resolved)
            .Include(v => v.Block)
            .Include(v => v.Owners).ThenInclude(o => o.Owner)
            .OrderBy(v => v.VillaNo)
            .ToListAsync(ct);

        var placedIds = rows.SelectMany(r => r.Units).Where(u => u.VillaId != null).Select(u => u.VillaId!.Value).ToHashSet();

        var balances = await GetVillaBalancesAsync(resolved, ct);
        var openDueCounts = await _db.Dues.AsNoTracking()
            .Where(d => d.SiteId == resolved && (d.Status == DueStatus.Open || d.Status == DueStatus.PartiallyPaid))
            .GroupBy(d => d.VillaId)
            .Select(g => new { VillaId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var dueMap = openDueCounts.ToDictionary(x => x.VillaId, x => x.Count);

        var rowDtos = rows.Select(r => new SiteMapRowDto(
            r.SitePlanRowId, r.Name, r.BlockId, r.Block?.Name, r.X, r.Y, r.Rotation, r.UnitWidth, r.UnitDepth,
            r.Units.Count, r.Units.OrderBy(u => u.Sequence).Select(u => MapUnit(u, balances, dueMap)).ToList())).ToList();

        var unplaced = allVillas.Where(v => !placedIds.Contains(v.VillaId))
            .Select(v => new SiteMapVillaOptionDto(v.VillaId, v.VillaNo, v.Block?.Name,
                JoinedOwners(v), v.Owners.Where(o => o.IsActive).Select(o => o.Owner!.Phone).FirstOrDefault()))
            .ToList();

        var unitCount = rowDtos.Sum(r => r.UnitCount);
        var debtorVillas = balances.Count(b => b.Value > 0.5m);
        var stats = new SiteMapStatsDto(allVillas.Count, placedIds.Count, unplaced.Count, rowDtos.Count, unitCount,
            Math.Max(0, unitCount - placedIds.Count), debtorVillas, balances.Where(b => b.Value > 0.5m).Sum(b => b.Value));

        var blocks = await _db.Blocks.AsNoTracking().Where(b => b.SiteId == resolved).OrderBy(b => b.Name)
            .Select(b => new BlockDto(b.BlockId, b.Name, b.Villas.Count(v => !v.IsDeleted)))
            .ToListAsync(ct);

        var objects = await _db.SitePlanObjects.AsNoTracking()
            .Where(o => o.SitePlanId == plan.SitePlanId && !o.IsDeleted)
            .OrderBy(o => o.SortOrder).ThenBy(o => o.SitePlanObjectId)
            .Select(o => new SitePlanObjectDto(o.SitePlanObjectId, o.Name, o.ObjectType, o.X, o.Y,
                o.Width, o.Height, o.Rotation, o.Color, o.Notes))
            .ToListAsync(ct);

        var planDto = new SiteMapPlanDto(plan.SitePlanId, plan.Name, plan.Width, plan.Height, plan.BackgroundMode, plan.ShowUnitLabels,
            plan.GridSize, plan.SnapToGrid, plan.ShowGrid);
        return new SiteMapDto(planDto, rowDtos, unplaced, blocks, stats, objects);
    }

    private static SiteMapUnitDto MapUnit(SitePlanUnit unit, Dictionary<long, decimal> balances, Dictionary<long, int> dueMap)
    {
        var villa = unit.Villa;
        var villaId = unit.VillaId;
        return new SiteMapUnitDto(
            unit.SitePlanUnitId, unit.Sequence, unit.Label, villaId,
            villa?.VillaNo, villa?.Block?.Name,
            villa is null ? null : JoinedOwners(villa),
            villa?.Owners.Where(o => o.IsActive).Select(o => o.Owner!.Phone).FirstOrDefault(),
            villa?.Tenants.Where(t => t.IsActive).Select(t => t.Tenant!.FullName).FirstOrDefault(),
            villaId is null ? 0 : balances.GetValueOrDefault(villaId.Value),
            villaId is null ? 0 : dueMap.GetValueOrDefault(villaId.Value),
            villa?.IsOccupied ?? false,
            villa?.Status.ToString());
    }

    private static string? JoinedOwners(Villa villa)
    {
        var names = villa.Owners.Where(o => !o.IsDeleted && o.IsActive).Select(o => o.Owner!.FullName).ToList();
        return names.Count == 0 ? null : string.Join(", ", names);
    }

    private async Task<Dictionary<long, decimal>> GetVillaBalancesAsync(long siteId, CancellationToken ct)
    {
        var accounts = await _db.Accounts.AsNoTracking()
            .Where(a => a.SiteId == siteId && a.VillaId != null)
            .Select(a => new { a.AccountId, VillaId = a.VillaId!.Value, a.OpeningBalance })
            .ToListAsync(ct);
        var transactions = await _db.AccountTransactions.AsNoTracking()
            .Where(t => t.SiteId == siteId)
            .Select(t => new { t.AccountId, t.DebitAmount, t.CreditAmount })
            .ToListAsync(ct);

        var accountVilla = accounts.ToDictionary(a => a.AccountId, a => a.VillaId);
        var balances = new Dictionary<long, decimal>();
        foreach (var account in accounts)
            balances[account.VillaId] = balances.GetValueOrDefault(account.VillaId) + account.OpeningBalance;
        foreach (var tx in transactions)
        {
            if (!accountVilla.TryGetValue(tx.AccountId, out var villaId)) continue;
            balances[villaId] = balances.GetValueOrDefault(villaId) + tx.DebitAmount - tx.CreditAmount;
        }
        return balances;
    }

    private async Task<SitePlan> EnsurePlanAsync(long siteId, CancellationToken ct)
    {
        var plan = await _db.SitePlans.FirstOrDefaultAsync(p => p.SiteId == siteId, ct);
        if (plan is null)
        {
            plan = new SitePlan { SiteId = siteId, Width = 1300, Height = 1160, CreatedUserId = _user.UserId };
            _db.SitePlans.Add(plan);
            await _db.SaveChangesAsync(ct);
        }

        if (!await _db.SitePlanRows.AnyAsync(r => r.SitePlanId == plan.SitePlanId, ct))
            await BuildAutoLayoutAsync(plan, SiteMapLayout.DefaultColumns, 7, ct);

        return plan;
    }

    // ---------------- ROW CRUD ----------------
    public async Task<SiteMapRowDto> CreateRowAsync(CreateSiteMapRowRequest r, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var plan = await EnsurePlanAsync(siteId, ct);
        if (r.UnitCount is < 1 or > 30) throw new AppException("Yuva sayısı 1-30 arasında olmalıdır.");

        var sortOrder = await _db.SitePlanRows.Where(x => x.SitePlanId == plan.SitePlanId)
            .Select(x => (int?)x.SortOrder).MaxAsync(ct) ?? -1;
        sortOrder++;

        var grid = SiteMapLayout.SlotAt(sortOrder, plan.Width, r.UnitCount, r.UnitWidth, r.UnitDepth);

        var row = new SitePlanRow
        {
            SiteId = siteId, SitePlanId = plan.SitePlanId, BlockId = r.BlockId,
            Name = string.IsNullOrWhiteSpace(r.Name) ? $"Sıra {sortOrder + 1}" : r.Name.Trim(),
            UnitCount = r.UnitCount, X = r.X ?? grid.X, Y = r.Y ?? grid.Y, Rotation = r.Rotation,
            UnitWidth = r.UnitWidth, UnitDepth = r.UnitDepth, SortOrder = sortOrder,
            CreatedUserId = _user.UserId
        };
        _db.SitePlanRows.Add(row);
        await _db.SaveChangesAsync(ct);

        for (var i = 1; i <= r.UnitCount; i++)
            _db.SitePlanUnits.Add(new SitePlanUnit
            {
                SiteId = siteId, SitePlanRowId = row.SitePlanRowId, Sequence = i, CreatedUserId = _user.UserId
            });
        await _db.SaveChangesAsync(ct);

        await ResizePlanIfNeededAsync(plan, ct);
        return (await GetAsync(siteId, ct)).Rows.First(x => x.SitePlanRowId == row.SitePlanRowId);
    }

    public async Task<SiteMapRowDto> UpdateRowAsync(long rowId, UpdateSiteMapRowRequest r, CancellationToken ct = default)
    {
        var row = await _db.SitePlanRows.Include(x => x.Units)
            .FirstOrDefaultAsync(x => x.SitePlanRowId == rowId, ct) ?? throw AppException.NotFound("Sıra bulunamadı.");
        EnsureSite(row.SiteId);
        if (r.UnitCount is < 1 or > 30) throw new AppException("Yuva sayısı 1-30 arasında olmalıdır.");

        var current = row.Units.Count;
        if (r.UnitCount < current)
        {
            var removable = row.Units.Where(u => u.Sequence > r.UnitCount).ToList();
            if (removable.Any(u => u.VillaId != null))
                throw AppException.Conflict("Azaltılacak yuvalarda eşleşmiş villa var. Önce eşleşmeleri kaldırın.");
            foreach (var unit in removable)
            {
                unit.IsDeleted = true;
                unit.UpdatedDate = DateTime.UtcNow;
            }
        }
        else if (r.UnitCount > current)
        {
            for (var i = current + 1; i <= r.UnitCount; i++)
                _db.SitePlanUnits.Add(new SitePlanUnit
                {
                    SiteId = row.SiteId, SitePlanRowId = row.SitePlanRowId, Sequence = i, CreatedUserId = _user.UserId
                });
        }

        row.Name = string.IsNullOrWhiteSpace(r.Name) ? row.Name : r.Name.Trim();
        row.BlockId = r.BlockId;
        row.UnitCount = r.UnitCount;
        row.Rotation = r.Rotation;
        row.UnitWidth = r.UnitWidth;
        row.UnitDepth = r.UnitDepth;
        row.UpdatedDate = DateTime.UtcNow;
        row.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);

        var plan = await _db.SitePlans.FirstAsync(p => p.SitePlanId == row.SitePlanId, ct);
        await ResizePlanIfNeededAsync(plan, ct);

        return (await GetAsync(row.SiteId, ct)).Rows.First(x => x.SitePlanRowId == rowId);
    }

    public async Task<SiteMapRowDto> MoveRowAsync(long rowId, MoveSiteMapRowRequest r, CancellationToken ct = default)
    {
        var row = await _db.SitePlanRows.FirstOrDefaultAsync(x => x.SitePlanRowId == rowId, ct)
                  ?? throw AppException.NotFound("Sıra bulunamadı.");
        EnsureSite(row.SiteId);
        row.X = Math.Max(0, Math.Round(r.X, 2));
        row.Y = Math.Max(0, Math.Round(r.Y, 2));
        if (r.Rotation.HasValue) row.Rotation = r.Rotation.Value;
        row.UpdatedDate = DateTime.UtcNow;
        row.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);

        var plan = await _db.SitePlans.FirstAsync(p => p.SitePlanId == row.SitePlanId, ct);
        await ResizePlanIfNeededAsync(plan, ct);
        return (await GetAsync(row.SiteId, ct)).Rows.First(x => x.SitePlanRowId == rowId);
    }

    public async Task DeleteRowAsync(long rowId, CancellationToken ct = default)
    {
        var row = await _db.SitePlanRows.Include(x => x.Units).FirstOrDefaultAsync(x => x.SitePlanRowId == rowId, ct)
                  ?? throw AppException.NotFound("Sıra bulunamadı.");
        EnsureSite(row.SiteId);
        row.IsDeleted = true;
        foreach (var unit in row.Units)
        {
            unit.VillaId = null;
            unit.Label = null;
            unit.IsDeleted = true;
            unit.UpdatedDate = DateTime.UtcNow;
        }
        row.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    // ---------------- ASSIGN ----------------
    public async Task<SiteMapUnitDto> AssignUnitAsync(long unitId, AssignSiteMapUnitRequest r, CancellationToken ct = default)
    {
        var unit = await _db.SitePlanUnits.FirstOrDefaultAsync(u => u.SitePlanUnitId == unitId, ct)
                   ?? throw AppException.NotFound("Yuva bulunamadı.");
        EnsureSite(unit.SiteId);

        var villa = await _db.Villas.Include(v => v.Block).FirstOrDefaultAsync(v => v.VillaId == r.VillaId && v.SiteId == unit.SiteId, ct)
                    ?? throw AppException.NotFound("Villa bulunamadı.");

        var otherUnits = await _db.SitePlanUnits.Where(u => u.SiteId == unit.SiteId && u.VillaId == villa.VillaId && u.SitePlanUnitId != unitId)
            .ToListAsync(ct);
        foreach (var other in otherUnits)
        {
            other.VillaId = null;
            other.Label = null;
            other.UpdatedDate = DateTime.UtcNow;
        }

        if (!string.IsNullOrWhiteSpace(r.NewVillaNo))
        {
            var newNo = r.NewVillaNo.Trim();
            if (!string.Equals(newNo, villa.VillaNo, StringComparison.OrdinalIgnoreCase))
            {
                if (await _db.Villas.AnyAsync(v => v.SiteId == villa.SiteId && v.VillaNo == newNo && v.VillaId != villa.VillaId, ct))
                    throw AppException.Conflict($"'{newNo}' villa numarası bu sitede zaten kullanılıyor.");

                villa.VillaNo = newNo;
                villa.UpdatedDate = DateTime.UtcNow;
                villa.UpdatedUserId = _user.UserId;

                var mainAccount = await _db.Accounts
                    .FirstOrDefaultAsync(a => a.VillaId == villa.VillaId && a.AccountType == AccountType.Villa, ct);
                if (mainAccount is not null)
                {
                    mainAccount.AccountNo = $"{newNo}-CARI";
                    mainAccount.Name = $"Villa {newNo} Cari Hesabı";
                    mainAccount.UpdatedDate = DateTime.UtcNow;
                }
            }
        }

        unit.VillaId = villa.VillaId;
        unit.Label = villa.VillaNo;
        unit.UpdatedDate = DateTime.UtcNow;
        unit.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);

        var map = await GetAsync(unit.SiteId, ct);
        return map.Rows.SelectMany(x => x.Units).First(x => x.SitePlanUnitId == unitId);
    }

    public async Task<SiteMapUnitDto> UnassignUnitAsync(long unitId, CancellationToken ct = default)
    {
        var unit = await _db.SitePlanUnits.FirstOrDefaultAsync(u => u.SitePlanUnitId == unitId, ct)
                   ?? throw AppException.NotFound("Yuva bulunamadı.");
        EnsureSite(unit.SiteId);
        unit.VillaId = null;
        unit.Label = null;
        unit.UpdatedDate = DateTime.UtcNow;
        unit.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);

        var map = await GetAsync(unit.SiteId, ct);
        return map.Rows.SelectMany(x => x.Units).First(x => x.SitePlanUnitId == unitId);
    }

    // ---------------- AUTO LAYOUT ----------------
    public async Task<SiteMapDto> AutoLayoutAsync(AutoLayoutRequest r, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var plan = await EnsurePlanAsync(siteId, ct);
        var columns = Math.Clamp(r.Columns, 1, 8);
        var unitsPerRow = Math.Clamp(r.UnitsPerRow, 1, 20);

        var oldRows = await _db.SitePlanRows.Where(x => x.SitePlanId == plan.SitePlanId).Include(x => x.Units).ToListAsync(ct);
        foreach (var old in oldRows)
        {
            foreach (var unit in old.Units)
            {
                unit.IsDeleted = true;
                unit.VillaId = null;
                unit.Label = null;
            }
            old.IsDeleted = true;
        }
        await _db.SaveChangesAsync(ct);

        await BuildAutoLayoutAsync(plan, columns, unitsPerRow, ct);
        return await GetAsync(siteId, ct);
    }

    private async Task BuildAutoLayoutAsync(SitePlan plan, int columns, int unitsPerRow, CancellationToken ct)
    {
        var villas = await _db.Villas.AsNoTracking().Where(v => v.SiteId == plan.SiteId).Include(v => v.Block)
            .OrderBy(v => v.Block!.Name).ThenBy(v => v.VillaNo).ToListAsync(ct);
        var blocks = await _db.Blocks.AsNoTracking().Where(b => b.SiteId == plan.SiteId).OrderBy(b => b.Name).ToListAsync(ct);

        var groups = villas.GroupBy(v => v.BlockId).OrderBy(g => g.Key is null ? 1 : 0)
            .ThenBy(g => blocks.FirstOrDefault(b => b.BlockId == g.Key)?.Name).ToList();

        var rows = new List<SitePlanRow>();
        foreach (var group in groups)
        {
            var block = blocks.FirstOrDefault(b => b.BlockId == group.Key);
            var chunks = group.OrderBy(v => v.VillaNo).Chunk(unitsPerRow).ToList();
            for (var i = 0; i < chunks.Count; i++)
            {
                var chunk = chunks[i];
                rows.Add(new SitePlanRow
                {
                    SiteId = plan.SiteId, SitePlanId = plan.SitePlanId, BlockId = group.Key,
                    Name = block is null ? $"{i + 1}. Sıra" : $"{block.Name} · {i + 1}. Sıra",
                    UnitCount = chunk.Length, UnitWidth = SiteMapLayout.DefaultUnitWidth,
                    UnitDepth = SiteMapLayout.DefaultUnitDepth, CreatedUserId = _user.UserId
                });
            }
        }

        for (var index = 0; index < rows.Count; index++)
        {
            var slot = SiteMapLayout.SlotAt(index, plan.Width, unitsPerRow, SiteMapLayout.DefaultUnitWidth,
                SiteMapLayout.DefaultUnitDepth, columns);
            rows[index].X = slot.X;
            rows[index].Y = slot.Y;
            rows[index].Rotation = slot.Rotation;
            rows[index].SortOrder = index;
        }

        _db.SitePlanRows.AddRange(rows);
        await _db.SaveChangesAsync(ct);

        var units = new List<SitePlanUnit>();
        var unitIndex = 0;
        foreach (var group in groups)
        {
            var chunks = group.OrderBy(v => v.VillaNo).Chunk(unitsPerRow).ToList();
            for (var i = 0; i < chunks.Count; i++)
            {
                var row = rows[unitIndex++];
                var sequence = 1;
                foreach (var villa in chunks[i])
                {
                    units.Add(new SitePlanUnit
                    {
                        SiteId = plan.SiteId, SitePlanRowId = row.SitePlanRowId, Sequence = sequence++,
                        VillaId = villa.VillaId, Label = villa.VillaNo, CreatedUserId = _user.UserId
                    });
                }
            }
        }
        _db.SitePlanUnits.AddRange(units);

        plan.Height = SiteMapLayout.RequiredHeight(rows.Count, plan.Width, unitsPerRow,
            SiteMapLayout.DefaultUnitDepth, SiteMapLayout.DefaultUnitWidth, plan.Height, columns);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<SiteMapPlanDto> UpdatePlanAsync(UpdateSiteMapPlanRequest r, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(null, _user);
        var plan = await EnsurePlanAsync(siteId, ct);
        if (!string.IsNullOrWhiteSpace(r.Name)) plan.Name = r.Name.Trim();
        if (!string.IsNullOrWhiteSpace(r.BackgroundMode)) plan.BackgroundMode = r.BackgroundMode;
        if (r.Width is >= 600 and <= 4000) plan.Width = r.Width.Value;
        if (r.Height is >= 600 and <= 4000) plan.Height = r.Height.Value;
        if (r.ShowUnitLabels.HasValue) plan.ShowUnitLabels = r.ShowUnitLabels.Value;
        if (r.GridSize is >= 5 and <= 100) plan.GridSize = r.GridSize.Value;
        if (r.SnapToGrid.HasValue) plan.SnapToGrid = r.SnapToGrid.Value;
        if (r.ShowGrid.HasValue) plan.ShowGrid = r.ShowGrid.Value;
        plan.UpdatedDate = DateTime.UtcNow;
        plan.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);
        return new SiteMapPlanDto(plan.SitePlanId, plan.Name, plan.Width, plan.Height, plan.BackgroundMode, plan.ShowUnitLabels,
            plan.GridSize, plan.SnapToGrid, plan.ShowGrid);
    }

    private async Task ResizePlanIfNeededAsync(SitePlan plan, CancellationToken ct)
    {
        var rows = await _db.SitePlanRows.Where(r => r.SitePlanId == plan.SitePlanId).ToListAsync(ct);
        if (rows.Count == 0) return;
        var maxBottom = rows.Max(r => r.Y + r.UnitDepth + 70);
        var maxRight = rows.Max(r => r.X + r.UnitWidth * r.UnitCount + 40);
        var newHeight = Math.Max(980, (int)Math.Ceiling(maxBottom));
        var newWidth = Math.Max(plan.Width, (int)Math.Ceiling(maxRight));
        if (newHeight == plan.Height && newWidth == plan.Width) return;
        plan.Height = newHeight;
        plan.Width = newWidth;
        plan.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<SiteMapDto> SwapRowsAsync(long rowId, long otherRowId, CancellationToken ct = default)
    {
        if (rowId == otherRowId) throw new AppException("Aynı bina ile yer değiştirilemez.");
        var rows = await _db.SitePlanRows.Where(r => r.SitePlanRowId == rowId || r.SitePlanRowId == otherRowId).ToListAsync(ct);
        if (rows.Count != 2) throw AppException.NotFound("Bina bulunamadı.");
        var first = rows.First(r => r.SitePlanRowId == rowId);
        var second = rows.First(r => r.SitePlanRowId == otherRowId);
        EnsureSite(first.SiteId);
        if (second.SiteId != first.SiteId) throw AppException.Forbidden("Farklı site binaları yer değiştiremez.");

        (first.X, second.X) = (second.X, first.X);
        (first.Y, second.Y) = (second.Y, first.Y);
        (first.Rotation, second.Rotation) = (second.Rotation, first.Rotation);
        (first.SortOrder, second.SortOrder) = (second.SortOrder, first.SortOrder);
        var now = DateTime.UtcNow;
        first.UpdatedDate = now; second.UpdatedDate = now;
        first.UpdatedUserId = _user.UserId; second.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);
        return await GetAsync(first.SiteId, ct);
    }

    private void EnsureSite(long siteId)
    {
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && _user.SiteId != siteId)
            throw AppException.Forbidden("Bu siteye erişim yetkiniz yok.");
    }
}
