using Microsoft.EntityFrameworkCore;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Entities;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Application.Features.Dues;

public class DueFilter : PageRequest
{
    public long? SiteId { get; set; }
    public long? VillaId { get; set; }
    public string? Period { get; set; }
    public DueStatus? Status { get; set; }
    public string? Search { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool OnlyOverdue { get; set; }
    public long? DefinitionId { get; set; }
}

public record DueListItemDto(long DueId, long VillaId, string VillaNo, string? BlockName, string Description,
    string Period, decimal Amount, decimal InterestAmount, decimal PaidAmount, decimal RemainingAmount,
    DateTime DueDate, DueStatus Status, bool IsOverdue);

public record DueDefinitionDto(long DueDefinitionId, string Name, decimal Amount, string Period, DateTime DueDate,
    DueScope Scope, string? BlockIds, string? VillaIds, bool IsGenerated, DateTime? GeneratedDate, string? Description,
    int GeneratedDueCount, decimal GeneratedTotal);

public record CreateDueDefinitionRequest(string Name, decimal Amount, string Period, DateTime DueDate,
    DueScope Scope = DueScope.AllVillas, string? BlockIds = null, string? VillaIds = null, string? Description = null);

public record DuePreviewItemDto(long VillaId, string VillaNo, string? BlockName, decimal Amount, bool AlreadyGenerated);
public record DuePreviewDto(long DueDefinitionId, string Name, int TargetCount, int AlreadyGeneratedCount,
    decimal TotalAmount, IReadOnlyList<DuePreviewItemDto> Items);

public record GenerateDuesRequest(long DueDefinitionId, List<long>? VillaIds = null, bool SkipExisting = true);
public record GenerateDuesResultDto(int TargetCount, int CreatedCount, int SkippedCount, decimal TotalAmount,
    IReadOnlyList<string> Errors, IReadOnlyList<long> CreatedDueIds);

public record CreateManualDueRequest(long VillaId, decimal Amount, string Description, DateTime? DueDate,
    string? Period = null, string TransactionTypeCode = "AIDAT");
public record ApplyInterestResultDto(int AffectedCount, decimal TotalInterest);

public interface IDueService
{
    Task<PagedResult<DueListItemDto>> GetDuesAsync(DueFilter filter, CancellationToken ct = default);
    Task<IReadOnlyList<DueDefinitionDto>> GetDefinitionsAsync(long? siteId, CancellationToken ct = default);
    Task<DueDefinitionDto> CreateDefinitionAsync(CreateDueDefinitionRequest request, CancellationToken ct = default);
    Task<DueDefinitionDto> UpdateDefinitionAsync(long id, CreateDueDefinitionRequest request, CancellationToken ct = default);
    Task DeleteDefinitionAsync(long id, CancellationToken ct = default);
    Task<DuePreviewDto> PreviewAsync(long id, CancellationToken ct = default);
    Task<GenerateDuesResultDto> GenerateAsync(GenerateDuesRequest request, CancellationToken ct = default);
    Task<DueListItemDto> CreateManualDueAsync(CreateManualDueRequest request, CancellationToken ct = default);
    Task<ApplyInterestResultDto> ApplyInterestAsync(long? siteId, CancellationToken ct = default);
    Task<IReadOnlyList<DueListItemDto>> GetVillaDuesAsync(long villaId, bool onlyOpen, CancellationToken ct = default);
}

public class DueService : IDueService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public DueService(IApplicationDbContext db, ICurrentUser user) { _db = db; _user = user; }

    public async Task<PagedResult<DueListItemDto>> GetDuesAsync(DueFilter f, CancellationToken ct = default)
    {
        var siteId = Scope.SiteId(f.SiteId, _user);
        var q = _db.Dues.AsNoTracking().Where(d => d.SiteId == siteId);

        if (_user.VillaId is > 0) q = q.Where(d => d.VillaId == _user.VillaId);
        if (f.VillaId is > 0) q = q.Where(d => d.VillaId == f.VillaId);
        if (!string.IsNullOrWhiteSpace(f.Period)) q = q.Where(d => d.Period == f.Period);
        if (f.Status.HasValue) q = q.Where(d => d.Status == f.Status);
        if (f.DefinitionId is > 0) q = q.Where(d => d.DueDefinitionId == f.DefinitionId);
        if (f.StartDate.HasValue) q = q.Where(d => d.DueDate >= f.StartDate.Value.Date);
        if (f.EndDate.HasValue) q = q.Where(d => d.DueDate <= f.EndDate.Value.Date);
        if (f.OnlyOverdue) q = q.Where(d => d.DueDate < DateTime.UtcNow.Date &&
            (d.Status == DueStatus.Open || d.Status == DueStatus.PartiallyPaid));
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim().ToLower();
            q = q.Where(d => d.Villa!.VillaNo.ToLower().Contains(s) || d.Description.ToLower().Contains(s));
        }

        q = q.OrderByDescending(d => d.DueDate).ThenByDescending(d => d.DueId);
        var total = await q.CountAsync(ct);
        var today = DateTime.UtcNow.Date;
        var items = await q.Skip(f.Skip).Take(f.PageSize).Select(d => new DueListItemDto(
            d.DueId, d.VillaId, d.Villa!.VillaNo, d.Villa.Block!.Name, d.Description, d.Period,
            d.Amount, d.InterestAmount, d.PaidAmount, d.Amount + d.InterestAmount - d.PaidAmount,
            d.DueDate, d.Status, d.DueDate < today && d.Status != DueStatus.Paid && d.Status != DueStatus.Cancelled
        )).ToListAsync(ct);

        return new PagedResult<DueListItemDto> { Items = items, Page = f.Page, PageSize = f.PageSize, TotalCount = total };
    }

    public async Task<IReadOnlyList<DueListItemDto>> GetVillaDuesAsync(long villaId, bool onlyOpen, CancellationToken ct = default)
    {
        if (_user.VillaId is > 0 && villaId != _user.VillaId && !_user.IsSuperAdmin)
            throw AppException.Forbidden("Yalnızca kendi villanızın borçlarını görüntüleyebilirsiniz.");
        var today = DateTime.UtcNow.Date;
        var q = _db.Dues.AsNoTracking().Where(d => d.VillaId == villaId);
        if (onlyOpen) q = q.Where(d => d.Status == DueStatus.Open || d.Status == DueStatus.PartiallyPaid);
        return await q.OrderBy(d => d.DueDate).Select(d => new DueListItemDto(d.DueId, d.VillaId, d.Villa!.VillaNo,
            d.Villa.Block!.Name, d.Description, d.Period, d.Amount, d.InterestAmount, d.PaidAmount,
            d.Amount + d.InterestAmount - d.PaidAmount, d.DueDate, d.Status,
            d.DueDate < today && d.Status != DueStatus.Paid && d.Status != DueStatus.Cancelled)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DueDefinitionDto>> GetDefinitionsAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var defs = await _db.DueDefinitions.AsNoTracking().Where(d => d.SiteId == resolved)
            .OrderByDescending(d => d.Period).ThenByDescending(d => d.DueDefinitionId).ToListAsync(ct);
        var stats = await _db.Dues.AsNoTracking()
            .Where(d => d.SiteId == resolved && d.DueDefinitionId != null && d.Status != DueStatus.Cancelled)
            .GroupBy(d => d.DueDefinitionId!.Value)
            .Select(g => new { DefinitionId = g.Key, Count = g.Count(), Total = g.Sum(x => (double)x.Amount) })
            .ToListAsync(ct);

        return defs.Select(d =>
        {
            var stat = stats.FirstOrDefault(s => s.DefinitionId == d.DueDefinitionId);
            return new DueDefinitionDto(d.DueDefinitionId, d.Name, d.Amount, d.Period, d.DueDate, d.Scope,
                d.BlockIds, d.VillaIds, d.IsGenerated, d.GeneratedDate, d.Description,
                stat?.Count ?? 0, (decimal)(stat?.Total ?? 0));
        }).ToList();
    }

    public async Task<DueDefinitionDto> CreateDefinitionAsync(CreateDueDefinitionRequest r, CancellationToken ct = default)
    {
        ValidateDefinition(r);
        var siteId = Scope.SiteId(null, _user);
        var def = new DueDefinition
        {
            SiteId = siteId, Name = r.Name.Trim(), Amount = r.Amount, Period = r.Period, DueDate = r.DueDate.Date,
            Scope = r.Scope, BlockIds = r.BlockIds, VillaIds = r.VillaIds, Description = r.Description,
            CreatedUserId = _user.UserId
        };
        _db.DueDefinitions.Add(def);
        await _db.SaveChangesAsync(ct);
        return (await GetDefinitionsAsync(siteId, ct)).First(x => x.DueDefinitionId == def.DueDefinitionId);
    }

    public async Task<DueDefinitionDto> UpdateDefinitionAsync(long id, CreateDueDefinitionRequest r, CancellationToken ct = default)
    {
        var def = await _db.DueDefinitions.FirstOrDefaultAsync(d => d.DueDefinitionId == id, ct)
                  ?? throw AppException.NotFound("Aidat tanımı bulunamadı.");
        EnsureSite(def.SiteId);
        if (def.IsGenerated) throw AppException.Conflict("Borçları üretilmiş tanım değiştirilemez. Yeni bir tanım oluşturun.");
        ValidateDefinition(r);
        def.Name = r.Name.Trim();
        def.Amount = r.Amount;
        def.Period = r.Period;
        def.DueDate = r.DueDate.Date;
        def.Scope = r.Scope;
        def.BlockIds = r.BlockIds;
        def.VillaIds = r.VillaIds;
        def.Description = r.Description;
        def.UpdatedDate = DateTime.UtcNow;
        def.UpdatedUserId = _user.UserId;
        await _db.SaveChangesAsync(ct);
        return (await GetDefinitionsAsync(def.SiteId, ct)).First(x => x.DueDefinitionId == id);
    }

    public async Task DeleteDefinitionAsync(long id, CancellationToken ct = default)
    {
        var def = await _db.DueDefinitions.FirstOrDefaultAsync(d => d.DueDefinitionId == id, ct)
                  ?? throw AppException.NotFound("Aidat tanımı bulunamadı.");
        EnsureSite(def.SiteId);
        if (await _db.Dues.AnyAsync(d => d.DueDefinitionId == id && d.Status != DueStatus.Cancelled, ct))
            throw AppException.Conflict("Üretilmiş borcu bulunan tanım silinemez.");
        def.IsDeleted = true;
        def.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<DuePreviewDto> PreviewAsync(long id, CancellationToken ct = default)
    {
        var def = await _db.DueDefinitions.AsNoTracking().FirstOrDefaultAsync(d => d.DueDefinitionId == id, ct)
                  ?? throw AppException.NotFound("Aidat tanımı bulunamadı.");
        EnsureSite(def.SiteId);

        var villas = await ResolveScopeVillasAsync(def, ct);
        var existing = await _db.Dues.AsNoTracking()
            .Where(d => d.DueDefinitionId == id && d.Status != DueStatus.Cancelled)
            .Select(d => d.VillaId).ToListAsync(ct);
        var existingSet = existing.ToHashSet();

        var items = villas.Select(v => new DuePreviewItemDto(v.VillaId, v.VillaNo, v.BlockName, def.Amount,
            existingSet.Contains(v.VillaId))).ToList();

        return new DuePreviewDto(def.DueDefinitionId, def.Name, items.Count,
            items.Count(i => i.AlreadyGenerated), items.Where(i => !i.AlreadyGenerated).Sum(i => i.Amount), items);
    }

    private async Task<List<(long VillaId, string VillaNo, string? BlockName)>> ResolveScopeVillasAsync(DueDefinition def, CancellationToken ct)
    {
        var q = _db.Villas.AsNoTracking().Where(v => v.SiteId == def.SiteId && !v.IsDeleted && v.Status == VillaStatus.Active);
        if (def.Scope == DueScope.Block)
        {
            var ids = ParseIds(def.BlockIds);
            q = q.Where(v => v.BlockId != null && ids.Contains(v.BlockId.Value));
        }
        else if (def.Scope == DueScope.SelectedVillas)
        {
            var ids = ParseIds(def.VillaIds);
            q = q.Where(v => ids.Contains(v.VillaId));
        }
        var list = await q.OrderBy(v => v.VillaNo).Select(v => new { v.VillaId, v.VillaNo, BlockName = v.Block!.Name }).ToListAsync(ct);
        return list.Select(x => (x.VillaId, x.VillaNo, x.BlockName)).ToList();
    }

    public async Task<GenerateDuesResultDto> GenerateAsync(GenerateDuesRequest r, CancellationToken ct = default)
    {
        var def = await _db.DueDefinitions.FirstOrDefaultAsync(d => d.DueDefinitionId == r.DueDefinitionId, ct)
                  ?? throw AppException.NotFound("Aidat tanımı bulunamadı.");
        EnsureSite(def.SiteId);

        var villas = await ResolveScopeVillasAsync(def, ct);
        if (r.VillaIds is { Count: > 0 })
            villas = villas.Where(v => r.VillaIds.Contains(v.VillaId)).ToList();

        var existing = await _db.Dues.Where(d => d.DueDefinitionId == def.DueDefinitionId && d.Status != DueStatus.Cancelled)
            .Select(d => d.VillaId).ToListAsync(ct);
        var existingSet = existing.ToHashSet();

        var dueType = await _db.TransactionTypes.FirstOrDefaultAsync(t => t.Code == "AIDAT", ct)
                      ?? throw new AppException("AIDAT işlem türü tanımlı değil.");
        var accounts = await _db.Accounts.Where(a => a.AccountType == AccountType.Villa && a.VillaId != null)
            .ToListAsync(ct);

        var errors = new List<string>();
        var createdIds = new List<long>();
        var created = 0;
        var skipped = 0;
        decimal total = 0;

        await using var tx = await _db.BeginTransactionAsync(ct);
        try
        {
            foreach (var v in villas)
            {
                if (existingSet.Contains(v.VillaId) && r.SkipExisting) { skipped++; continue; }

                var account = accounts.FirstOrDefault(a => a.VillaId == v.VillaId);
                if (account is null)
                {
                    errors.Add($"Villa {v.VillaNo}: cari hesap bulunamadı, borç oluşturulmadı.");
                    continue;
                }

                var due = new Due
                {
                    SiteId = def.SiteId, VillaId = v.VillaId, AccountId = account.AccountId,
                    DueDefinitionId = def.DueDefinitionId, TransactionTypeId = dueType.TransactionTypeId,
                    Period = def.Period, Description = $"{def.Name} ({def.Period})", Amount = def.Amount,
                    DueDate = def.DueDate, Status = DueStatus.Open, CreatedUserId = _user.UserId
                };
                _db.Dues.Add(due);
                await _db.SaveChangesAsync(ct);

                _db.AccountTransactions.Add(new AccountTransaction
                {
                    SiteId = def.SiteId, AccountId = account.AccountId, TransactionTypeId = dueType.TransactionTypeId,
                    TransactionDate = def.DueDate, DebitAmount = def.Amount, CreditAmount = 0,
                    Description = due.Description, DueId = due.DueId, CreatedUserId = _user.UserId
                });
                createdIds.Add(due.DueId);
                created++;
                total += def.Amount;
            }

            def.IsGenerated = true;
            def.GeneratedDate = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }

        return new GenerateDuesResultDto(villas.Count, created, skipped, total, errors, createdIds);
    }

    public async Task<DueListItemDto> CreateManualDueAsync(CreateManualDueRequest r, CancellationToken ct = default)
    {
        if (r.Amount <= 0) throw new AppException("Tutar 0'dan büyük olmalıdır.");
        var villa = await _db.Villas.Include(v => v.Block).FirstOrDefaultAsync(v => v.VillaId == r.VillaId, ct)
                    ?? throw AppException.NotFound("Villa bulunamadı.");
        EnsureSite(villa.SiteId);

        var account = await _db.Accounts.FirstOrDefaultAsync(a => a.VillaId == r.VillaId && a.AccountType == AccountType.Villa, ct)
                      ?? throw AppException.NotFound("Villa cari hesabı bulunamadı.");
        var type = await _db.TransactionTypes.FirstOrDefaultAsync(t => t.Code == r.TransactionTypeCode, ct)
                   ?? throw AppException.NotFound("İşlem türü bulunamadı.");

        var due = new Due
        {
            SiteId = villa.SiteId, VillaId = villa.VillaId, AccountId = account.AccountId,
            TransactionTypeId = type.TransactionTypeId, Period = r.Period ?? (r.DueDate ?? DateTime.UtcNow).ToString("yyyy-MM"),
            Description = r.Description, Amount = r.Amount, DueDate = (r.DueDate ?? DateTime.UtcNow).Date,
            Status = DueStatus.Open, CreatedUserId = _user.UserId
        };
        _db.Dues.Add(due);
        await _db.SaveChangesAsync(ct);

        _db.AccountTransactions.Add(new AccountTransaction
        {
            SiteId = villa.SiteId, AccountId = account.AccountId, TransactionTypeId = type.TransactionTypeId,
            TransactionDate = due.DueDate, DebitAmount = due.Amount, Description = due.Description,
            DueId = due.DueId, CreatedUserId = _user.UserId
        });
        await _db.SaveChangesAsync(ct);

        return new DueListItemDto(due.DueId, villa.VillaId, villa.VillaNo, villa.Block?.Name, due.Description,
            due.Period, due.Amount, 0, 0, due.Amount, due.DueDate, due.Status, due.DueDate < DateTime.UtcNow.Date);
    }

    public async Task<ApplyInterestResultDto> ApplyInterestAsync(long? siteId, CancellationToken ct = default)
    {
        var resolved = Scope.SiteId(siteId, _user);
        var param = await _db.InterestParameters.FirstOrDefaultAsync(p => p.SiteId == resolved && p.IsActive, ct);
        if (param is null) throw AppException.NotFound("Gecikme faizi parametresi tanımlı değil.");

        var today = DateTime.UtcNow.Date;
        var dues = await _db.Dues.Where(d => d.SiteId == resolved &&
            (d.Status == DueStatus.Open || d.Status == DueStatus.PartiallyPaid) && d.DueDate < today).ToListAsync(ct);

        var faizType = await _db.TransactionTypes.FirstOrDefaultAsync(t => t.Code == "FAIZ", ct)
                       ?? throw new AppException("FAIZ işlem türü tanımlı değil.");

        decimal totalApplied = 0;
        var affected = 0;
        foreach (var due in dues)
        {
            var days = (today - due.DueDate).Days - param.GraceDays;
            if (days <= 0) continue;
            var baseAmount = due.Amount - due.PaidAmount;
            if (baseAmount <= 0) continue;

            var calculated = Math.Round(baseAmount * (param.MonthlyRate / 100m) * (days / 30m), 2);
            var diff = calculated - due.InterestAmount;
            if (Math.Abs(diff) < 0.01m) continue;

            due.InterestAmount = calculated;
            due.UpdatedDate = DateTime.UtcNow;
            _db.AccountTransactions.Add(new AccountTransaction
            {
                SiteId = due.SiteId, AccountId = due.AccountId, TransactionTypeId = faizType.TransactionTypeId,
                TransactionDate = DateTime.UtcNow, DebitAmount = diff > 0 ? diff : 0,
                CreditAmount = diff < 0 ? -diff : 0,
                Description = $"Gecikme faizi düzeltmesi - {due.Description}", DueId = due.DueId,
                CreatedUserId = _user.UserId
            });
            totalApplied += diff;
            affected++;
        }
        await _db.SaveChangesAsync(ct);
        return new ApplyInterestResultDto(affected, totalApplied);
    }

    private static List<long> ParseIds(string? csv)
        => string.IsNullOrWhiteSpace(csv) ? new List<long>() : csv.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => long.TryParse(x.Trim(), out var id) ? id : 0).Where(id => id > 0).ToList();

    private static void ValidateDefinition(CreateDueDefinitionRequest r)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(r.Name)) errors["name"] = new[] { "Tanım adı zorunludur." };
        if (r.Amount <= 0) errors["amount"] = new[] { "Tutar 0'dan büyük olmalıdır." };
        if (string.IsNullOrWhiteSpace(r.Period) || r.Period.Length != 7) errors["period"] = new[] { "Dönem yyyy-MM formatında olmalıdır." };
        if (errors.Count > 0) throw new AppException("Doğrulama hatası.", 400, errors);
    }

    private void EnsureSite(long siteId)
    {
        if (!_user.IsSuperAdmin && _user.SiteId is > 0 && _user.SiteId != siteId)
            throw AppException.Forbidden("Bu siteye erişim yetkiniz yok.");
    }
}
