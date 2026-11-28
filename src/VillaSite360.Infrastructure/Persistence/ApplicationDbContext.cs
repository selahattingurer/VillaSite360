using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using VillaSite360.Application.Common;
using VillaSite360.Domain.Common;
using VillaSite360.Domain.Entities;

namespace VillaSite360.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    private readonly ICurrentUser? _currentUser;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ICurrentUser? currentUser = null)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<Site> Sites => Set<Site>();
    public DbSet<Block> Blocks => Set<Block>();
    public DbSet<Villa> Villas => Set<Villa>();
    public DbSet<Owner> Owners => Set<Owner>();
    public DbSet<VillaOwner> VillaOwners => Set<VillaOwner>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<VillaTenant> VillaTenants => Set<VillaTenant>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<EmergencyContact> EmergencyContacts => Set<EmergencyContact>();
    public DbSet<SitePlan> SitePlans => Set<SitePlan>();
    public DbSet<SiteBranding> SiteBrandings => Set<SiteBranding>();
    public DbSet<SitePlanRow> SitePlanRows => Set<SitePlanRow>();
    public DbSet<SitePlanUnit> SitePlanUnits => Set<SitePlanUnit>();
    public DbSet<SitePlanObject> SitePlanObjects => Set<SitePlanObject>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AccountTransaction> AccountTransactions => Set<AccountTransaction>();
    public DbSet<TransactionType> TransactionTypes => Set<TransactionType>();
    public DbSet<DueDefinition> DueDefinitions => Set<DueDefinition>();
    public DbSet<Due> Dues => Set<Due>();
    public DbSet<InterestParameter> InterestParameters => Set<InterestParameter>();
    public DbSet<Collection> Collections => Set<Collection>();
    public DbSet<CollectionAllocation> CollectionAllocations => Set<CollectionAllocation>();
    public DbSet<IncomeCategory> IncomeCategories => Set<IncomeCategory>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
    public DbSet<CashAccount> CashAccounts => Set<CashAccount>();
    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
    public DbSet<Income> Incomes => Set<Income>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Transfer> Transfers => Set<Transfer>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();
    public DbSet<VoucherLine> VoucherLines => Set<VoucherLine>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<AdvanceRequest> AdvanceRequests => Set<AdvanceRequest>();
    public DbSet<AssetCategory> AssetCategories => Set<AssetCategory>();
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<MaintenancePlan> MaintenancePlans => Set<MaintenancePlan>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();
    public DbSet<TicketCategory> TicketCategories => Set<TicketCategory>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketHistory> TicketHistories => Set<TicketHistory>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<AnnouncementRead> AnnouncementReads => Set<AnnouncementRead>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<DocumentFolder> DocumentFolders => Set<DocumentFolder>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserSite> UserSites => Set<UserSite>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<LoginLog> LoginLogs => Set<LoginLog>();

    public Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default)
        => Database.BeginTransactionAsync(ct);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var isSqlite = Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true;

        // Tüm BaseEntity'ler için soft delete filtresi
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                var param = System.Linq.Expressions.Expression.Parameter(entityType.ClrType, "e");
                var prop = System.Linq.Expressions.Expression.Property(param, nameof(BaseEntity.IsDeleted));
                var body = System.Linq.Expressions.Expression.Equal(prop, System.Linq.Expressions.Expression.Constant(false));
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(System.Linq.Expressions.Expression.Lambda(body, param));

                // Hassas alan uzunlukları
                if (entityType.ClrType == typeof(User))
                    modelBuilder.Entity<User>().Property(u => u.PasswordHash).HasMaxLength(255);
            }
        }

        modelBuilder.Entity<Site>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(30).IsRequired();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<Block>(e =>
        {
            e.HasIndex(x => new { x.SiteId, x.Name }).IsUnique();
            e.HasOne(x => x.Site).WithMany(x => x.Blocks).HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Villa>(e =>
        {
            e.HasIndex(x => new { x.SiteId, x.VillaNo }).IsUnique();
            e.Property(x => x.VillaNo).HasMaxLength(30).IsRequired();
            e.HasOne(x => x.Block).WithMany(x => x.Villas).HasForeignKey(x => x.BlockId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Site).WithMany(x => x.Villas).HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Owner>(e => e.HasIndex(x => new { x.SiteId, x.FullName }));
        modelBuilder.Entity<Tenant>(e => e.HasIndex(x => new { x.SiteId, x.FullName }));

        modelBuilder.Entity<VillaOwner>(e =>
        {
            e.HasOne(x => x.Villa).WithMany(x => x.Owners).HasForeignKey(x => x.VillaId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Owner).WithMany(x => x.Villas).HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.VillaId, x.OwnerId, x.IsActive });
        });

        modelBuilder.Entity<VillaTenant>(e =>
        {
            e.HasOne(x => x.Villa).WithMany(x => x.Tenants).HasForeignKey(x => x.VillaId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Tenant).WithMany(x => x.Villas).HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.VillaId, x.IsActive });
        });

        modelBuilder.Entity<SiteBranding>(e =>
        {
            e.HasIndex(x => x.SiteId).IsUnique();
            e.Property(x => x.PrimaryColor).HasMaxLength(20);
            e.Property(x => x.AccentColor).HasMaxLength(20);
            e.Property(x => x.Tagline).HasMaxLength(250);
            e.Property(x => x.LoginTitle).HasMaxLength(300);
            e.Property(x => x.LoginSubtitle).HasMaxLength(500);
            e.HasOne(x => x.Site).WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SitePlan>(e =>
        {
            e.HasIndex(x => x.SiteId);
            e.HasMany(x => x.Rows).WithOne(x => x.Plan).HasForeignKey(x => x.SitePlanId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Objects).WithOne(x => x.Plan).HasForeignKey(x => x.SitePlanId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SitePlanObject>(e =>
        {
            e.HasIndex(x => x.SiteId);
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.ObjectType).HasMaxLength(40);
            e.Property(x => x.Color).HasMaxLength(20);
        });

        modelBuilder.Entity<SitePlanRow>(e =>
        {
            e.HasIndex(x => new { x.SiteId, x.SortOrder });
            e.HasOne(x => x.Block).WithMany().HasForeignKey(x => x.BlockId).OnDelete(DeleteBehavior.SetNull);
            e.HasMany(x => x.Units).WithOne(x => x.Row).HasForeignKey(x => x.SitePlanRowId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SitePlanUnit>(e =>
        {
            e.HasIndex(x => new { x.SiteId, x.VillaId });
            e.HasOne(x => x.Villa).WithMany().HasForeignKey(x => x.VillaId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Vehicle>(e => e.HasOne(x => x.Villa).WithMany(x => x.Vehicles).HasForeignKey(x => x.VillaId).OnDelete(DeleteBehavior.Cascade));
        modelBuilder.Entity<EmergencyContact>(e => e.HasOne(x => x.Villa).WithMany().HasForeignKey(x => x.VillaId).OnDelete(DeleteBehavior.Cascade));

        modelBuilder.Entity<Account>(e =>
        {
            e.HasIndex(x => new { x.SiteId, x.AccountNo }).IsUnique();
            e.HasOne(x => x.Villa).WithMany(x => x.Accounts).HasForeignKey(x => x.VillaId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Owner).WithMany(x => x.Accounts).HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Tenant).WithMany(x => x.Accounts).HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AccountTransaction>(e =>
        {
            e.HasIndex(x => new { x.AccountId, x.TransactionDate });
            e.HasIndex(x => x.SiteId);
            e.HasOne(x => x.Account).WithMany(x => x.Transactions).HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.TransactionType).WithMany().HasForeignKey(x => x.TransactionTypeId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.IdempotencyKey);
        });

        modelBuilder.Entity<TransactionType>(e => e.HasIndex(x => x.Code).IsUnique());
        modelBuilder.Entity<DueDefinition>(e => e.HasIndex(x => new { x.SiteId, x.Period, x.Name }));
        modelBuilder.Entity<Due>(e =>
        {
            e.HasIndex(x => new { x.VillaId, x.Period });
            e.HasIndex(x => new { x.SiteId, x.Status, x.DueDate });
            e.HasOne(x => x.Villa).WithMany().HasForeignKey(x => x.VillaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DueDefinition).WithMany(x => x.Dues).HasForeignKey(x => x.DueDefinitionId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Collection>(e =>
        {
            e.HasIndex(x => new { x.SiteId, x.CollectionDate });
            e.HasIndex(x => x.ReceiptNo).IsUnique();
            e.HasIndex(x => x.IdempotencyKey);
            e.HasOne(x => x.Villa).WithMany().HasForeignKey(x => x.VillaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<CollectionAllocation>(e =>
        {
            e.HasOne(x => x.Collection).WithMany(x => x.Allocations).HasForeignKey(x => x.CollectionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Due).WithMany(x => x.Allocations).HasForeignKey(x => x.DueId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Income>(e => e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.IncomeCategoryId).OnDelete(DeleteBehavior.Restrict));
        modelBuilder.Entity<Expense>(e => e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.ExpenseCategoryId).OnDelete(DeleteBehavior.Restrict));
        modelBuilder.Entity<IncomeCategory>(e => e.HasIndex(x => new { x.SiteId, x.Code }).IsUnique());
        modelBuilder.Entity<ExpenseCategory>(e => e.HasIndex(x => new { x.SiteId, x.Code }).IsUnique());

        modelBuilder.Entity<Employee>(e =>
        {
            e.HasIndex(x => new { x.SiteId, x.EmployeeNo }).IsUnique();
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Position).WithMany().HasForeignKey(x => x.PositionId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<LeaveRequest>(e =>
        {
            e.HasOne(x => x.Employee).WithMany(x => x.LeaveRequests).HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.LeaveType).WithMany().HasForeignKey(x => x.LeaveTypeId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AdvanceRequest>(e =>
            e.HasOne(x => x.Employee).WithMany(x => x.AdvanceRequests).HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade));

        modelBuilder.Entity<Asset>(e =>
        {
            e.HasIndex(x => new { x.SiteId, x.AssetCode }).IsUnique();
            e.HasOne(x => x.Category).WithMany(x => x.Assets).HasForeignKey(x => x.AssetCategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AssignedEmployee).WithMany(x => x.AssignedAssets).HasForeignKey(x => x.AssignedEmployeeId).OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<MaintenancePlan>(e =>
        {
            e.HasOne(x => x.Asset).WithMany(x => x.MaintenancePlans).HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<MaintenanceRecord>(e =>
        {
            e.HasOne(x => x.Asset).WithMany(x => x.MaintenanceRecords).HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Plan).WithMany(x => x.Records).HasForeignKey(x => x.MaintenancePlanId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Ticket>(e =>
        {
            e.HasIndex(x => new { x.SiteId, x.Status, x.OpenDate });
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.TicketCategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Villa).WithMany().HasForeignKey(x => x.VillaId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.AssignedEmployee).WithMany(x => x.AssignedTickets).HasForeignKey(x => x.AssignedEmployeeId).OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<TicketHistory>(e =>
            e.HasOne(x => x.Ticket).WithMany(x => x.History).HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Cascade));

        modelBuilder.Entity<Announcement>(e => e.HasIndex(x => new { x.SiteId, x.IsPublished, x.PublishDate }));
        modelBuilder.Entity<AnnouncementRead>(e => e.HasIndex(x => new { x.AnnouncementId, x.UserId }).IsUnique());

        modelBuilder.Entity<Document>(e =>
        {
            e.HasOne(x => x.Folder).WithMany(x => x.Documents).HasForeignKey(x => x.DocumentFolderId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Villa).WithMany().HasForeignKey(x => x.VillaId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(x => new { x.SiteId, x.Email }).IsUnique();
            e.HasIndex(x => new { x.SiteId, x.UserName }).IsUnique();
            e.HasOne(x => x.Site).WithMany().HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<Role>(e =>
        {
            e.HasIndex(x => new { x.SiteId, x.RoleName });
        });
        modelBuilder.Entity<Permission>(e => e.HasIndex(x => x.Code).IsUnique());
        modelBuilder.Entity<UserRole>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.RoleId }).IsUnique();
            e.HasOne(x => x.User).WithMany(x => x.Roles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Role).WithMany(x => x.Users).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<RolePermission>(e =>
        {
            e.HasIndex(x => new { x.RoleId, x.PermissionId }).IsUnique();
            e.HasOne(x => x.Role).WithMany(x => x.Permissions).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Permission).WithMany().HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<RefreshToken>(e => e.HasIndex(x => x.TokenHash).IsUnique());
        modelBuilder.Entity<AuditLog>(e => e.HasIndex(x => new { x.TableName, x.RecordId, x.CreatedDate }));
        modelBuilder.Entity<LoginLog>(e => e.HasIndex(x => x.CreatedDate));

        // SQLite: decimal -> double dönüşümü (sıralama/karşılaştırma doğru çalışsın diye)
        if (isSqlite)
        {
            var decimalClr = typeof(decimal);
            var nullableDecimalClr = typeof(decimal?);
            foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetProperties()))
            {
                var clr = property.ClrType;
                if (clr == decimalClr || clr == nullableDecimalClr)
                {
                    var converterType = typeof(DecimalToDoubleConverter<>).MakeGenericType(clr);
                    property.SetValueConverter((Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter)Activator.CreateInstance(converterType)!);
                }
            }
        }
        else
        {
            foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetProperties())
                         .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
            {
                property.SetColumnType("decimal(18,2)");
            }
        }
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var userId = _currentUser?.UserId;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity.CreatedDate == default) entry.Entity.CreatedDate = now;
                    entry.Entity.CreatedUserId ??= userId;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedDate = now;
                    entry.Entity.UpdatedUserId = userId;
                    break;
            }
        }

        var pendingAudits = BuildAuditLogs();

        var result = await base.SaveChangesAsync(cancellationToken);

        if (pendingAudits.Count > 0)
        {
            foreach (var (audit, entry) in pendingAudits)
            {
                var pk = entry.Metadata.FindPrimaryKey()?.Properties.FirstOrDefault();
                if (pk is not null && audit.RecordId is null or 0)
                {
                    var value = entry.Property(pk.Name).CurrentValue;
                    if (value is not null && long.TryParse(value.ToString(), out var id)) audit.RecordId = id;
                }
            }
            AuditLogs.AddRange(pendingAudits.Select(x => x.Audit));
            await base.SaveChangesAsync(cancellationToken);
        }

        return result;
    }

    private List<(AuditLog Audit, EntityEntry Entry)> BuildAuditLogs()
    {
        var result = new List<(AuditLog, EntityEntry)>();
        var siteId = _currentUser?.SiteId;
        var userId = _currentUser?.UserId;

        var ignored = new HashSet<Type> { typeof(AuditLog), typeof(LoginLog), typeof(RefreshToken) };

        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is not BaseEntity) continue;
            if (ignored.Contains(entry.Entity.GetType())) continue;
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;

            var actionType = entry.State switch
            {
                EntityState.Added => "Create",
                EntityState.Modified => "Update",
                _ => "Delete"
            };

            var newValue = entry.State == EntityState.Deleted ? null : SerializeEntity(entry);
            var oldValue = entry.State == EntityState.Added ? null : SerializeOriginal(entry);

            result.Add((new AuditLog
            {
                SiteId = siteId,
                UserId = userId,
                TableName = entry.Entity.GetType().Name,
                ActionType = actionType,
                OldValue = Truncate(oldValue),
                NewValue = Truncate(newValue),
                CreatedDate = DateTime.UtcNow
            }, entry));
        }
        return result;
    }

    private static string? SerializeEntity(EntityEntry entry)
    {
        var dict = new Dictionary<string, object?>();
        foreach (var p in entry.Properties)
        {
            if (p.Metadata.Name is "PasswordHash" or "IdentityNumber") continue;
            dict[p.Metadata.Name] = p.CurrentValue;
        }
        return JsonSerializer.Serialize(dict);
    }

    private static string? SerializeOriginal(EntityEntry entry)
    {
        var dict = new Dictionary<string, object?>();
        foreach (var p in entry.Properties.Where(p => p.IsModified))
        {
            if (p.Metadata.Name is "PasswordHash" or "IdentityNumber") continue;
            dict[p.Metadata.Name] = p.OriginalValue;
        }
        return dict.Count == 0 ? null : JsonSerializer.Serialize(dict);
    }

    private static string? Truncate(string? value)
        => value is null ? null : value.Length > 8000 ? value[..8000] : value;
}

public class DecimalToDoubleConverter<T> : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<T, double>
{
    public DecimalToDoubleConverter()
        : base(
            v => v == null ? 0d : Convert.ToDouble(v, System.Globalization.CultureInfo.InvariantCulture),
            v => (T)Convert.ChangeType(v, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T), System.Globalization.CultureInfo.InvariantCulture))
    {
    }
}
