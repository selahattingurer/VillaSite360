using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.SiteMap;
using VillaSite360.Domain.Entities;
using VillaSite360.Domain.Enums;

namespace VillaSite360.Infrastructure.Persistence;

/// <summary>Uygulama ilk çalıştığında idempotent biçimde örnek veri oluşturur.</summary>
public static class DbInitializer
{
    public static async Task SeedAsync(ApplicationDbContext db, IPasswordHasher hasher, ILogger? logger = null)
    {
        await db.Database.EnsureCreatedAsync();
        if (await db.Sites.IgnoreQueryFilters().AnyAsync())
        {
            logger?.LogInformation("Seed verisi mevcut, tekrar oluşturulmadı.");
            return;
        }

        logger?.LogInformation("Örnek veri oluşturuluyor...");
        var rnd = new Random(360);
        var now = DateTime.UtcNow;
        var today = now.Date;

        // ---------- Roller ve izinler ----------
        var permissions = PermissionCatalog.All.Select(p => new Permission
        {
            Code = p.Code, Name = p.Name, Group = p.Group
        }).ToList();
        db.Permissions.AddRange(permissions);
        await db.SaveChangesAsync();

        var permissionMap = permissions.ToDictionary(p => p.Code);
        var roleEntities = new List<Role>();
        foreach (var (roleName, codes) in PermissionCatalog.RoleDefaults)
        {
            var role = new Role { RoleName = roleName, IsSystem = true, Description = roleName };
            db.Roles.Add(role);
            await db.SaveChangesAsync();
            db.RolePermissions.AddRange(codes.Distinct().Select(code => new RolePermission
            {
                RoleId = role.RoleId, PermissionId = permissionMap[code].PermissionId
            }));
            roleEntities.Add(role);
        }
        await db.SaveChangesAsync();
        var roleMap = roleEntities.ToDictionary(r => r.RoleName);

        // ---------- Site, bloklar, villalar ----------
        var site = new Site
        {
            Code = "VS360", Name = "VillaSite360 Park Evleri", City = "İstanbul", District = "Beykoz",
            Latitude = 41.1212, Longitude = 29.0951,
            Address = "Park Evleri Mevkii No:1 Beykoz / İstanbul", Phone = "0216 000 36 36",
            Email = "info@villasite360.local", ManagerName = "Murat Yıldız", Status = SiteStatus.Active
        };
        db.Sites.Add(site);
        await db.SaveChangesAsync();

        // İkinci demo site (çoklu site + farklı marka)
        var site2 = new Site
        {
            Code = "MARMARA", Name = "Marmara Villaları", City = "Bursa", District = "Nilüfer",
            Latitude = 40.2130, Longitude = 28.9720,
            Address = "Marmara Villaları, Nilüfer / Bursa", Phone = "0224 000 45 45",
            Email = "info@marmaravillalari.local", ManagerName = "Elif Demir", Status = SiteStatus.Active
        };
        db.Sites.Add(site2);
        await db.SaveChangesAsync();

        db.Blocks.AddRange(
            new Block { SiteId = site2.SiteId, Name = "A Blok", Description = "Göl manzaralı villalar" },
            new Block { SiteId = site2.SiteId, Name = "B Blok", Description = "Bahçe cepheli villalar" });

        db.SiteBrandings.AddRange(
            new SiteBranding
            {
                SiteId = site.SiteId, PrimaryColor = "#0f766e", AccentColor = "#2dd4bf",
                Tagline = "From Vision to Delivery",
                LoginTitle = "Site yönetiminin tüm süreçleri tek platformda",
                LoginSubtitle = "Operasyon, finans ve iletişim süreçlerini birleştiren; malik, kiracı ve yönetim ekipleri için rol bazlı, denetlenebilir ve çoklu siteye hazır ERP deneyimi.",
                WelcomeText = "Devam etmek için kurumsal hesabınızı kullanın.",
                SupportEmail = "destek@villasite360.com", SupportPhone = "0850 000 36 36",
                Address = "Park Evleri Mevkii No:1 Beykoz / İstanbul", WebsiteUrl = "https://villasite360.com"
            },
            new SiteBranding
            {
                SiteId = site2.SiteId, PrimaryColor = "#1d4ed8", AccentColor = "#38bdf8",
                Tagline = "Marmara'da yeni bir yaşam",
                LoginTitle = "Marmara Villaları sakin portalı",
                LoginSubtitle = "Site sakinleri ve yönetim ekibi için ortak iletişim, borç takibi ve talep yönetimi.",
                WelcomeText = "Marmara Villaları hesabınızla giriş yapın.",
                SupportEmail = "destek@marmaravillalari.local", SupportPhone = "0224 000 45 45",
                Address = "Marmara Villaları, Nilüfer / Bursa", WebsiteUrl = "https://marmaravillalari.local"
            });
        await db.SaveChangesAsync();

        var blockA = new Block { SiteId = site.SiteId, Name = "A Blok", Description = "Bahçe cepheli villalar" };
        var blockB = new Block { SiteId = site.SiteId, Name = "B Blok", Description = "Havuz cepheli villalar" };
        var blockC = new Block { SiteId = site.SiteId, Name = "C Blok", Description = "Orman manzaralı villalar" };
        db.Blocks.AddRange(blockA, blockB, blockC);
        await db.SaveChangesAsync();

        var villas = new List<Villa>();
        void AddBlockVillas(Block block, string prefix, int count)
        {
            for (var i = 1; i <= count; i++)
            {
                villas.Add(new Villa
                {
                    SiteId = site.SiteId, BlockId = block.BlockId, VillaNo = $"{prefix}{i:000}",
                    NetArea = 140 + rnd.Next(0, 90), GrossArea = 210 + rnd.Next(0, 140),
                    RoomCount = rnd.Next(4, 7), Floor = rnd.Next(1, 4),
                    Status = VillaStatus.Active, IsOccupied = false,
                    Address = $"{block.Name} {prefix}{i:000}"
                });
            }
        }
        AddBlockVillas(blockA, "A", 100);
        AddBlockVillas(blockB, "B", 80);
        AddBlockVillas(blockC, "C", 71); // toplam 251
        db.Villas.AddRange(villas);
        await db.SaveChangesAsync();

        // ---------- Site yerleşim planı (görsel genel görünüm) ----------
        var plan = new SitePlan
        {
            SiteId = site.SiteId, Name = "Site Yerleşim Planı", Width = 1300, Height = 1160,
            BackgroundMode = "Schematic", ShowUnitLabels = true
        };
        db.SitePlans.Add(plan);
        await db.SaveChangesAsync();

        var planRows = new List<SitePlanRow>();
        var planChunks = new List<(SitePlanRow Row, List<Villa> Villas)>();
        foreach (var block in new[] { blockA, blockB, blockC })
        {
            var blockVillas = villas.Where(v => v.BlockId == block.BlockId).OrderBy(v => v.VillaNo).ToList();
            var chunks = blockVillas.Chunk(7).ToList();
            for (var i = 0; i < chunks.Count; i++)
            {
                var row = new SitePlanRow
                {
                    SiteId = site.SiteId, SitePlanId = plan.SitePlanId, BlockId = block.BlockId,
                    Name = $"{block.Name} · {i + 1}. Bina", UnitCount = chunks[i].Length,
                    UnitWidth = SiteMapLayout.DefaultUnitWidth, UnitDepth = SiteMapLayout.DefaultUnitDepth,
                    SortOrder = planRows.Count
                };
                planRows.Add(row);
                planChunks.Add((row, chunks[i].ToList()));
            }
        }

        for (var i = 0; i < planRows.Count; i++)
        {
            var slot = SiteMapLayout.SlotAt(i, plan.Width, 7, SiteMapLayout.DefaultUnitWidth,
                SiteMapLayout.DefaultUnitDepth, SiteMapLayout.DefaultColumns);
            planRows[i].X = slot.X;
            planRows[i].Y = slot.Y;
            planRows[i].Rotation = slot.Rotation;
        }
        db.SitePlanRows.AddRange(planRows);
        await db.SaveChangesAsync();

        var planUnits = new List<SitePlanUnit>();
        foreach (var (row, rowVillas) in planChunks)
        {
            var sequence = 1;
            foreach (var villa in rowVillas)
            {
                planUnits.Add(new SitePlanUnit
                {
                    SiteId = site.SiteId, SitePlanRowId = row.SitePlanRowId, Sequence = sequence++,
                    VillaId = villa.VillaId, Label = villa.VillaNo
                });
            }
        }
        db.SitePlanUnits.AddRange(planUnits);
        plan.Height = SiteMapLayout.RequiredHeight(planRows.Count, plan.Width, 7,
            SiteMapLayout.DefaultUnitDepth, SiteMapLayout.DefaultUnitWidth, plan.Height, SiteMapLayout.DefaultColumns) + 320;

        var amenitySeed = new (string Type, string Name, string Color, double W, double H)[]
        {
            ("Pool", "Havuz", "#0ea5e9", 190, 100),
            ("Market", "Market", "#f59e0b", 150, 80),
            ("Clubhouse", "Sosyal Tesis", "#8b5cf6", 180, 90),
            ("Playground", "Çocuk Parkı", "#22c55e", 160, 90),
            ("Parking", "Otopark", "#64748b", 190, 100),
            ("Security", "Güvenlik Kulübesi", "#ef4444", 160, 75),
        };
        var seedObjects = new List<SitePlanObject>();
        for (var i = 0; i < amenitySeed.Length; i++)
        {
            var amenity = amenitySeed[i];
            seedObjects.Add(new SitePlanObject
            {
                SiteId = site.SiteId, SitePlanId = plan.SitePlanId, Name = amenity.Name, ObjectType = amenity.Type,
                Color = amenity.Color, Width = amenity.W, Height = amenity.H,
                X = 36 + i * 205, Y = plan.Height - 300 + (i / 5) * 115, SortOrder = i
            });
        }
        db.SitePlanObjects.AddRange(seedObjects);
        await db.SaveChangesAsync();

        // ---------- İşlem türleri, kategoriler, kasalar ----------
        var txTypes = new List<TransactionType>
        {
            new() { Code = "AIDAT", Name = "Aidat Borcu", Direction = TransactionDirection.Debit, IsSystem = true },
            new() { Code = "EK_AIDAT", Name = "Ek Aidat", Direction = TransactionDirection.Debit, IsSystem = true },
            new() { Code = "FAIZ", Name = "Gecikme Faizi", Direction = TransactionDirection.Debit, IsSystem = true },
            new() { Code = "CEZA", Name = "Ceza", Direction = TransactionDirection.Debit, IsSystem = true },
            new() { Code = "BORC", Name = "Manuel Borç", Direction = TransactionDirection.Debit, IsSystem = true },
            new() { Code = "TAHSILAT", Name = "Tahsilat", Direction = TransactionDirection.Credit, IsSystem = true },
            new() { Code = "IADE", Name = "İade / Ters Kayıt", Direction = TransactionDirection.Credit, IsSystem = true },
            new() { Code = "DUZELTME", Name = "Düzeltme", Direction = TransactionDirection.Credit, IsSystem = true }
        };
        db.TransactionTypes.AddRange(txTypes);
        await db.SaveChangesAsync();
        var txMap = txTypes.ToDictionary(t => t.Code);

        var incomeCategories = new[] { ("KIRA", "Ortak Alan Kiralama"), ("CEZA", "Ceza Gelirleri"), ("FAIZ", "Faiz Gelirleri"), ("BAGIS", "Bağış ve Diğer") }
            .Select(x => new IncomeCategory { SiteId = site.SiteId, Code = x.Item1, Name = x.Item2 }).ToList();
        var expenseCategories = new[]
            {
                ("MAAS", "Personel Maaş"), ("ELEKTRIK", "Elektrik"), ("SU", "Su"), ("TEMIZLIK", "Temizlik"),
                ("BAKIM", "Bakım-Onarım"), ("PEYZAJ", "Peyzaj"), ("GUVENLIK", "Güvenlik"), ("DIGER", "Diğer")
            }.Select(x => new ExpenseCategory { SiteId = site.SiteId, Code = x.Item1, Name = x.Item2 }).ToList();
        db.IncomeCategories.AddRange(incomeCategories);
        db.ExpenseCategories.AddRange(expenseCategories);

        var cash = new CashAccount { SiteId = site.SiteId, Name = "Site Kasası", OpeningBalance = 60_000m };
        var bank = new BankAccount
        {
            SiteId = site.SiteId, BankName = "Ziraat Bankası", AccountName = "VillaSite360 Park Evleri Yönetimi",
            Iban = "TR33 0001 0000 1234 5678 9012 34", Branch = "Beykoz", OpeningBalance = 4_000_000m
        };
        db.CashAccounts.Add(cash);
        db.BankAccounts.Add(bank);
        db.InterestParameters.Add(new InterestParameter
        {
            SiteId = site.SiteId, Name = "Aylık Gecikme Faizi", MonthlyRate = 2.5m, GraceDays = 5, IsCompound = false, IsActive = true
        });
        await db.SaveChangesAsync();

        // ---------- Personel ----------
        var departmentNames = new[] { "Yönetim", "Güvenlik", "Temizlik", "Teknik", "Peyzaj", "Muhasebe" };
        var departments = departmentNames.Select(n => new Department { SiteId = site.SiteId, Name = n }).ToList();
        var positionNames = new[] { "Site Müdürü", "Güvenlik Görevlisi", "Temizlik Personeli", "Tekniker", "Peyzaj Uzmanı", "Muhasebe Uzmanı", "Yardımcı Personel" };
        var positions = positionNames.Select(n => new Position { SiteId = site.SiteId, Name = n }).ToList();
        db.Departments.AddRange(departments);
        db.Positions.AddRange(positions);
        await db.SaveChangesAsync();

        var firstNames = new[] { "Ahmet", "Mehmet", "Ayşe", "Fatma", "Mustafa", "Emine", "Ali", "Zeynep", "Hasan", "Elif", "Hüseyin", "Merve", "İbrahim", "Selin", "Murat", "Derya", "Kemal", "Büşra", "Serkan", "Gamze", "Cem", "Ebru", "Burak", "Pınar", "Onur", "Cansu", "Levent", "Seda", "Yusuf", "Aslı" };
        var lastNames = new[] { "Yılmaz", "Kaya", "Demir", "Şahin", "Çelik", "Yıldız", "Yıldırım", "Öztürk", "Aydın", "Özdemir", "Arslan", "Doğan", "Kılıç", "Aslan", "Çetin", "Kara", "Koç", "Kurt", "Özkan", "Şimşek", "Polat", "Erdem", "Güneş", "Akın", "Bulut" };

        string PersonName() => $"{firstNames[rnd.Next(firstNames.Length)]} {lastNames[rnd.Next(lastNames.Length)]}";

        var employees = new List<Employee>
        {
            new() { SiteId = site.SiteId, EmployeeNo = "PRS-001", FirstName = "Murat", LastName = "Yıldız", Phone = "0532 100 20 30", Email = "murat.yildiz@villasite360.local", HireDate = today.AddYears(-4), DepartmentId = departments[0].DepartmentId, PositionId = positions[0].PositionId, Salary = 65_000m, BloodType = "A+" },
            new() { SiteId = site.SiteId, EmployeeNo = "PRS-002", FirstName = "Hakan", LastName = "Kurt", Phone = "0532 101 20 31", Email = "hakan.kurt@villasite360.local", HireDate = today.AddYears(-3), DepartmentId = departments[1].DepartmentId, PositionId = positions[1].PositionId, Salary = 32_000m, BloodType = "0+" },
            new() { SiteId = site.SiteId, EmployeeNo = "PRS-003", FirstName = "Sevgi", LastName = "Akın", Phone = "0532 102 20 32", Email = "sevgi.akin@villasite360.local", HireDate = today.AddYears(-2), DepartmentId = departments[2].DepartmentId, PositionId = positions[2].PositionId, Salary = 26_000m, BloodType = "B+" },
            new() { SiteId = site.SiteId, EmployeeNo = "PRS-004", FirstName = "Ramazan", LastName = "Polat", Phone = "0532 103 20 33", Email = "ramazan.polat@villasite360.local", HireDate = today.AddYears(-5), DepartmentId = departments[3].DepartmentId, PositionId = positions[3].PositionId, Salary = 38_000m, BloodType = "A-" },
            new() { SiteId = site.SiteId, EmployeeNo = "PRS-005", FirstName = "Nesrin", LastName = "Erdem", Phone = "0532 104 20 34", Email = "nesrin.erdem@villasite360.local", HireDate = today.AddYears(-1), DepartmentId = departments[4].DepartmentId, PositionId = positions[4].PositionId, Salary = 30_000m, BloodType = "AB+" },
            new() { SiteId = site.SiteId, EmployeeNo = "PRS-006", FirstName = "Gökhan", LastName = "Bulut", Phone = "0532 105 20 35", Email = "gokhan.bulut@villasite360.local", HireDate = today.AddYears(-2), DepartmentId = departments[5].DepartmentId, PositionId = positions[5].PositionId, Salary = 42_000m, BloodType = "0-" }
        };
        for (var i = 7; i <= 14; i++)
        {
            employees.Add(new Employee
            {
                SiteId = site.SiteId, EmployeeNo = $"PRS-{i:000}", FirstName = firstNames[rnd.Next(firstNames.Length)],
                LastName = lastNames[rnd.Next(lastNames.Length)], Phone = $"0532 {200 + i:000} 30 40",
                HireDate = today.AddMonths(-rnd.Next(3, 40)), DepartmentId = departments[rnd.Next(departments.Count)].DepartmentId,
                PositionId = positions[rnd.Next(2, positions.Count)].PositionId, Salary = 20_000 + rnd.Next(0, 10) * 1000,
                IsActive = true
            });
        }
        db.Employees.AddRange(employees);
        await db.SaveChangesAsync();

        var leaveTypes = new[]
        {
            new LeaveType { SiteId = site.SiteId, Name = "Yıllık İzin", DefaultDays = 14, IsPaid = true },
            new LeaveType { SiteId = site.SiteId, Name = "Hastalık İzni", DefaultDays = 10, IsPaid = true },
            new LeaveType { SiteId = site.SiteId, Name = "Mazeret İzni", DefaultDays = 5, IsPaid = true },
            new LeaveType { SiteId = site.SiteId, Name = "Ücretsiz İzin", DefaultDays = 30, IsPaid = false }
        };
        db.LeaveTypes.AddRange(leaveTypes);
        await db.SaveChangesAsync();

        // ---------- Malikler, kiracılar ----------
        var owners = new List<Owner>();
        for (var i = 0; i < 251; i++)
        {
            owners.Add(new Owner
            {
                SiteId = site.SiteId, FullName = PersonName(), Phone = $"05{rnd.Next(30, 60)} {rnd.Next(100, 999):000} {rnd.Next(10, 99)} {rnd.Next(10, 99)}",
                Email = $"malik{i + 1:000}@example.com", KvkkApproved = rnd.Next(0, 10) > 1,
                KvkkApprovedDate = today.AddMonths(-rnd.Next(1, 24)), IsActive = true
            });
        }
        var secondOwners = new List<Owner>();
        for (var i = 0; i < 34; i++)
        {
            secondOwners.Add(new Owner
            {
                SiteId = site.SiteId, FullName = PersonName(), Phone = $"05{rnd.Next(30, 60)} {rnd.Next(100, 999):000} {rnd.Next(10, 99)} {rnd.Next(10, 99)}",
                Email = $"ortak{i + 1:000}@example.com", KvkkApproved = true, KvkkApprovedDate = today.AddMonths(-6), IsActive = true
            });
        }
        db.Owners.AddRange(owners);
        db.Owners.AddRange(secondOwners);
        await db.SaveChangesAsync();

        var villaOwners = new List<VillaOwner>();
        for (var i = 0; i < villas.Count; i++)
        {
            villaOwners.Add(new VillaOwner
            {
                SiteId = site.SiteId, VillaId = villas[i].VillaId, OwnerId = owners[i].OwnerId,
                ShareRatio = i < 34 ? 50m : 100m, StartDate = today.AddYears(-rnd.Next(1, 12)), IsActive = true
            });
            if (i < 34)
            {
                villaOwners.Add(new VillaOwner
                {
                    SiteId = site.SiteId, VillaId = villas[i].VillaId, OwnerId = secondOwners[i].OwnerId,
                    ShareRatio = 50m, StartDate = today.AddYears(-rnd.Next(1, 8)), IsActive = true
                });
            }
        }
        db.VillaOwners.AddRange(villaOwners);

        var tenants = new List<Tenant>();
        var villaTenants = new List<VillaTenant>();
        for (var i = 0; i < villas.Count; i++)
        {
            var occupied = rnd.Next(0, 100) < 72;
            villas[i].IsOccupied = occupied;
            if (!occupied) continue;

            var tenant = new Tenant
            {
                SiteId = site.SiteId, FullName = PersonName(),
                Phone = $"05{rnd.Next(30, 60)} {rnd.Next(100, 999):000} {rnd.Next(10, 99)} {rnd.Next(10, 99)}",
                Email = $"kiraci{i + 1:000}@example.com", KvkkApproved = true, IsActive = true
            };
            tenants.Add(tenant);
            villaTenants.Add(new VillaTenant
            {
                SiteId = site.SiteId, VillaId = villas[i].VillaId, TenantId = 0, StartDate = today.AddMonths(-rnd.Next(2, 30)),
                RentAmount = 18_000 + rnd.Next(0, 30) * 1000, DepositAmount = 40_000, IsActive = true
            });
        }
        db.Tenants.AddRange(tenants);
        await db.SaveChangesAsync();
        for (var i = 0; i < tenants.Count; i++) villaTenants[i].TenantId = tenants[i].TenantId;
        db.VillaTenants.AddRange(villaTenants);
        await db.SaveChangesAsync();

        // ---------- Araçlar ----------
        var vehicles = new List<Vehicle>();
        for (var i = 0; i < villas.Count; i += 3)
        {
            vehicles.Add(new Vehicle
            {
                SiteId = site.SiteId, VillaId = villas[i].VillaId,
                Plate = $"{34 + rnd.Next(0, 40)} {string.Concat(Enumerable.Range(0, 3).Select(_ => (char)('A' + rnd.Next(0, 26))))} {rnd.Next(100, 999)}",
                Brand = new[] { "Renault", "Toyota", "Volkswagen", "Ford", "Hyundai", "BMW" }[rnd.Next(6)],
                Model = new[] { "Clio", "Corolla", "Passat", "Focus", "Tucson", "320i" }[rnd.Next(6)],
                Color = new[] { "Beyaz", "Siyah", "Gri", "Mavi", "Kırmızı" }[rnd.Next(5)]
            });
        }
        db.Vehicles.AddRange(vehicles);
        await db.SaveChangesAsync();

        // ---------- Cariler ----------
        var accounts = new List<Account>();
        var mainAccountByVilla = new Dictionary<long, Account>();
        foreach (var villa in villas)
        {
            var account = new Account
            {
                SiteId = site.SiteId, VillaId = villa.VillaId, AccountNo = $"{villa.VillaNo}-CARI",
                Name = $"Villa {villa.VillaNo} Cari Hesabı", AccountType = AccountType.Villa
            };
            accounts.Add(account);
            mainAccountByVilla[villa.VillaId] = account;
        }
        db.Accounts.AddRange(accounts);
        await db.SaveChangesAsync();

        var ownerAccounts = villaOwners.Select(vo => new Account
        {
            SiteId = site.SiteId, VillaId = vo.VillaId, OwnerId = vo.OwnerId,
            AccountNo = $"{villas.First(v => v.VillaId == vo.VillaId).VillaNo}-M{vo.OwnerId}",
            Name = $"Villa {villas.First(v => v.VillaId == vo.VillaId).VillaNo} Malik Cari",
            AccountType = AccountType.Owner
        }).ToList();
        db.Accounts.AddRange(ownerAccounts);

        var tenantAccounts = villaTenants.Select(vt => new Account
        {
            SiteId = site.SiteId, VillaId = vt.VillaId, TenantId = vt.TenantId,
            AccountNo = $"{villas.First(v => v.VillaId == vt.VillaId).VillaNo}-K{vt.TenantId}",
            Name = $"Villa {villas.First(v => v.VillaId == vt.VillaId).VillaNo} Kiracı Cari",
            AccountType = AccountType.Tenant
        }).ToList();
        db.Accounts.AddRange(tenantAccounts);
        await db.SaveChangesAsync();

        // ---------- Aidat tanımları ve borçlar ----------
        var dueDefinitions = new List<DueDefinition>();
        var baseFee = new Dictionary<long, decimal>();
        foreach (var villa in villas)
        {
            baseFee[villa.VillaId] = villa.BlockId == blockA.BlockId ? 3_000m
                : villa.BlockId == blockB.BlockId ? 2_600m : 2_300m;
        }

        for (var back = 7; back >= 0; back--)
        {
            var periodDate = new DateTime(today.Year, today.Month, 1).AddMonths(-back);
            var period = periodDate.ToString("yyyy-MM");
            var isCurrent = back == 0;
            var def = new DueDefinition
            {
                SiteId = site.SiteId, Name = isCurrent ? "Aylık Aidat" : "Aylık Aidat",
                Amount = 0, Period = period, DueDate = periodDate.AddDays(9),
                Scope = DueScope.AllVillas, IsGenerated = true, GeneratedDate = periodDate.AddDays(1),
                Description = $"{period} dönemi aidatı"
            };
            db.DueDefinitions.Add(def);
            dueDefinitions.Add(def);
        }
        await db.SaveChangesAsync();

        var dues = new List<Due>();
        var dueTransactions = new List<AccountTransaction>();
        for (var d = 0; d < dueDefinitions.Count; d++)
        {
            var def = dueDefinitions[d];
            var periodDate = DateTime.ParseExact(def.Period + "-01", "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            foreach (var villa in villas)
            {
                var amount = baseFee[villa.VillaId];
                var due = new Due
                {
                    SiteId = site.SiteId, VillaId = villa.VillaId, AccountId = mainAccountByVilla[villa.VillaId].AccountId,
                    DueDefinitionId = def.DueDefinitionId, TransactionTypeId = txMap["AIDAT"].TransactionTypeId,
                    Period = def.Period, Description = $"{def.Name} ({def.Period})", Amount = amount,
                    DueDate = def.DueDate, Status = DueStatus.Open
                };
                dues.Add(due);
            }
        }
        db.Dues.AddRange(dues);
        await db.SaveChangesAsync();

        foreach (var due in dues)
        {
            dueTransactions.Add(new AccountTransaction
            {
                SiteId = site.SiteId, AccountId = due.AccountId, TransactionTypeId = txMap["AIDAT"].TransactionTypeId,
                TransactionDate = due.DueDate, DebitAmount = due.Amount, CreditAmount = 0,
                Description = due.Description, DueId = due.DueId
            });
        }
        // Ek aidat: peyzaj düzenlemesi (tüm villalar)
        var extraDef = new DueDefinition
        {
            SiteId = site.SiteId, Name = "Ek Aidat - Peyzaj Düzenlemesi", Amount = 1_200m,
            Period = today.ToString("yyyy-MM"), DueDate = today.AddDays(15), Scope = DueScope.AllVillas,
            IsGenerated = true, GeneratedDate = now, Description = "Ortak alan peyzaj düzenlemesi ek aidatı"
        };
        db.DueDefinitions.Add(extraDef);
        await db.SaveChangesAsync();

        var extraDues = new List<Due>();
        foreach (var villa in villas)
        {
            var due = new Due
            {
                SiteId = site.SiteId, VillaId = villa.VillaId, AccountId = mainAccountByVilla[villa.VillaId].AccountId,
                DueDefinitionId = extraDef.DueDefinitionId, TransactionTypeId = txMap["EK_AIDAT"].TransactionTypeId,
                Period = extraDef.Period, Description = $"{extraDef.Name} ({extraDef.Period})", Amount = extraDef.Amount,
                DueDate = extraDef.DueDate, Status = DueStatus.Open
            };
            extraDues.Add(due);
        }
        db.Dues.AddRange(extraDues);
        await db.SaveChangesAsync();

        foreach (var due in extraDues)
        {
            dueTransactions.Add(new AccountTransaction
            {
                SiteId = site.SiteId, AccountId = due.AccountId, TransactionTypeId = txMap["EK_AIDAT"].TransactionTypeId,
                TransactionDate = due.DueDate, DebitAmount = due.Amount, CreditAmount = 0,
                Description = due.Description, DueId = due.DueId
            });
        }
        db.AccountTransactions.AddRange(dueTransactions);
        await db.SaveChangesAsync();

        // ---------- Tahsilatlar ----------
        var collections = new List<Collection>();
        var allocations = new List<CollectionAllocation>();
        var collectionDuePairs = new List<(Collection Collection, Due Due)>();
        var collectionTransactions = new List<AccountTransaction>();
        var receiptSeq = 1;
        var dueByVilla = dues.GroupBy(d => d.VillaId).ToDictionary(g => g.Key, g => g.OrderBy(d => d.DueDate).ToList());

        foreach (var villa in villas)
        {
            if (!dueByVilla.TryGetValue(villa.VillaId, out var villaDues)) continue;
            foreach (var due in villaDues)
            {
                var periodDate = DateTime.ParseExact(due.Period + "-01", "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                var isOld = periodDate < new DateTime(today.Year, today.Month, 1);
                var chance = isOld ? 90 : 55;
                if (rnd.Next(0, 100) >= chance) continue;

                var partial = rnd.Next(0, 100) < 14;
                var payAmount = partial ? Math.Round(due.Amount * 0.45m, 2) : due.Amount;
                var payDate = isOld
                    ? due.DueDate.AddDays(rnd.Next(-3, 20))
                    : today.AddDays(-rnd.Next(0, Math.Max(1, today.Day)));

                var collection = new Collection
                {
                    SiteId = site.SiteId, VillaId = villa.VillaId, AccountId = mainAccountByVilla[villa.VillaId].AccountId,
                    ReceiptNo = $"THS-{payDate:yyyy}-{receiptSeq++:000000}",
                    CollectionDate = payDate, Amount = payAmount,
                    PaymentMethod = rnd.Next(0, 100) < 42 ? PaymentMethod.Cash : PaymentMethod.BankTransfer,
                    CashAccountId = null, BankAccountId = bank.BankAccountId,
                    Description = $"{due.Period} dönemi aidat tahsilatı", Status = CollectionStatus.Active
                };
                if (collection.PaymentMethod == PaymentMethod.Cash)
                {
                    collection.CashAccountId = cash.CashAccountId;
                    collection.BankAccountId = null;
                }
                collections.Add(collection);
                collectionDuePairs.Add((collection, due));
                due.PaidAmount = payAmount;
                due.Status = payAmount >= due.Amount - 0.01m ? DueStatus.Paid : DueStatus.PartiallyPaid;
            }
        }
        // Ek aidatların bir kısmı ödenmiş olsun (haritada borçsuz villalar görünsün)
        foreach (var due in extraDues)
        {
            if (rnd.Next(0, 100) >= 58) continue;
            var payDate = due.DueDate.AddDays(-rnd.Next(0, 12));
            if (payDate > today) payDate = today;
            var collection = new Collection
            {
                SiteId = site.SiteId, VillaId = due.VillaId, AccountId = due.AccountId,
                ReceiptNo = $"THS-{payDate:yyyy}-{receiptSeq++:000000}",
                CollectionDate = payDate, Amount = due.Amount,
                PaymentMethod = rnd.Next(0, 100) < 40 ? PaymentMethod.Cash : PaymentMethod.BankTransfer,
                BankAccountId = bank.BankAccountId,
                Description = $"{due.Period} ek aidat tahsilatı", Status = CollectionStatus.Active
            };
            if (collection.PaymentMethod == PaymentMethod.Cash)
            {
                collection.CashAccountId = cash.CashAccountId;
                collection.BankAccountId = null;
            }
            collections.Add(collection);
            collectionDuePairs.Add((collection, due));
            due.PaidAmount = due.Amount;
            due.Status = DueStatus.Paid;
        }

        db.Collections.AddRange(collections);
        await db.SaveChangesAsync();

        foreach (var (collection, due) in collectionDuePairs)
        {
            allocations.Add(new CollectionAllocation
            {
                CollectionId = collection.CollectionId, DueId = due.DueId, Amount = collection.Amount
            });
            collectionTransactions.Add(new AccountTransaction
            {
                SiteId = site.SiteId, AccountId = collection.AccountId, TransactionTypeId = txMap["TAHSILAT"].TransactionTypeId,
                TransactionDate = collection.CollectionDate, DebitAmount = 0, CreditAmount = collection.Amount,
                Description = $"Tahsilat {collection.ReceiptNo}", CollectionId = collection.CollectionId
            });
        }
        db.CollectionAllocations.AddRange(allocations);
        db.AccountTransactions.AddRange(collectionTransactions);

        // Faiz uygulanmış örnekler
        var overdueDues = dues.Where(d => d.Status != DueStatus.Paid && d.DueDate < today).Take(60).ToList();
        foreach (var due in overdueDues)
        {
            var days = Math.Max(0, (today - due.DueDate).Days - 5);
            if (days == 0) continue;
            var remaining = due.Amount - due.PaidAmount;
            due.InterestAmount = Math.Round(remaining * 0.025m * (days / 30m), 2);
            if (due.InterestAmount <= 0) continue;
            db.AccountTransactions.Add(new AccountTransaction
            {
                SiteId = site.SiteId, AccountId = due.AccountId, TransactionTypeId = txMap["FAIZ"].TransactionTypeId,
                TransactionDate = today, DebitAmount = due.InterestAmount, CreditAmount = 0,
                Description = $"Gecikme faizi - {due.Description}", DueId = due.DueId
            });
        }
        await db.SaveChangesAsync();

        // ---------- Gelir / gider ----------
        var incomes = new List<Income>();
        var expenses = new List<Expense>();
        for (var back = 7; back >= 0; back--)
        {
            var month = new DateTime(today.Year, today.Month, 1).AddMonths(-back);
            var salaryTotal = employees.Where(e => e.IsActive).Sum(e => e.Salary ?? 0);
            expenses.Add(new Expense
            {
                SiteId = site.SiteId, ExpenseCategoryId = expenseCategories.First(c => c.Code == "MAAS").ExpenseCategoryId,
                ExpenseDate = month.AddDays(4), Amount = salaryTotal, PaymentMethod = PaymentMethod.BankTransfer,
                BankAccountId = bank.BankAccountId, Description = $"{month:MMMM yyyy} personel maaş ödemeleri", Vendor = "Personel"
            });
            expenses.Add(new Expense
            {
                SiteId = site.SiteId, ExpenseCategoryId = expenseCategories.First(c => c.Code == "ELEKTRIK").ExpenseCategoryId,
                ExpenseDate = month.AddDays(12), Amount = 38_000 + rnd.Next(0, 22) * 1000, PaymentMethod = PaymentMethod.BankTransfer,
                BankAccountId = bank.BankAccountId, Description = "Ortak alan elektrik faturası", Vendor = "Enerjisa"
            });
            expenses.Add(new Expense
            {
                SiteId = site.SiteId, ExpenseCategoryId = expenseCategories.First(c => c.Code == "SU").ExpenseCategoryId,
                ExpenseDate = month.AddDays(14), Amount = 14_000 + rnd.Next(0, 9) * 1000, PaymentMethod = PaymentMethod.BankTransfer,
                BankAccountId = bank.BankAccountId, Description = "Ortak alan su faturası", Vendor = "İSKİ"
            });
            if (back % 2 == 0)
            {
                expenses.Add(new Expense
                {
                    SiteId = site.SiteId, ExpenseCategoryId = expenseCategories.First(c => c.Code == "BAKIM").ExpenseCategoryId,
                    ExpenseDate = month.AddDays(18), Amount = 26_000 + rnd.Next(0, 25) * 1000, PaymentMethod = PaymentMethod.Cash,
                    CashAccountId = cash.CashAccountId, Description = "Havuz ve jeneratör bakımı",
                    Vendor = new[] { "Teknik Servis A.Ş.", "HavuzPro", "Asansör Bakım Ltd." }[rnd.Next(3)]
                });
            }
            if (back % 3 == 0)
            {
                expenses.Add(new Expense
                {
                    SiteId = site.SiteId, ExpenseCategoryId = expenseCategories.First(c => c.Code == "PEYZAJ").ExpenseCategoryId,
                    ExpenseDate = month.AddDays(20), Amount = 32_000, PaymentMethod = PaymentMethod.BankTransfer,
                    BankAccountId = bank.BankAccountId, Description = "Peyzaj bakım ve bitki temini", Vendor = "Yeşil Alan Ltd."
                });
            }
            incomes.Add(new Income
            {
                SiteId = site.SiteId, IncomeCategoryId = incomeCategories.First(c => c.Code == "KIRA").IncomeCategoryId,
                IncomeDate = month.AddDays(3), Amount = 45_000, PaymentMethod = PaymentMethod.BankTransfer,
                BankAccountId = bank.BankAccountId, Description = "Sosyal tesis kafeterya kira geliri", ReceiptNo = $"GEL-{month:yyyyMM}-01"
            });
            if (back % 2 == 0)
            {
                incomes.Add(new Income
                {
                    SiteId = site.SiteId, IncomeCategoryId = incomeCategories.First(c => c.Code == "CEZA").IncomeCategoryId,
                    IncomeDate = month.AddDays(22), Amount = 6_500 + rnd.Next(0, 5) * 1000, PaymentMethod = PaymentMethod.Cash,
                    CashAccountId = cash.CashAccountId, Description = "Ortak alan kullanım kuralları ceza geliri"
                });
            }
        }
        db.Incomes.AddRange(incomes);
        db.Expenses.AddRange(expenses);
        await db.SaveChangesAsync();

        // Bütçe
        var budgets = expenseCategories.Select(c => new Budget
        {
            SiteId = site.SiteId, Year = today.Year, Category = c.Name,
            PlannedAmount = c.Code switch
            {
                "MAAS" => 6_000_000m, "ELEKTRIK" => 600_000m, "SU" => 240_000m, "TEMIZLIK" => 360_000m,
                "BAKIM" => 480_000m, "PEYZAJ" => 420_000m, "GUVENLIK" => 720_000m, _ => 180_000m
            }
        }).ToList();
        db.Budgets.AddRange(budgets);
        await db.SaveChangesAsync();

        // ---------- Demirbaş ve bakım ----------
        var assetCategories = new[]
        {
            new AssetCategory { SiteId = site.SiteId, CategoryName = "Güvenlik", Icon = "safety" },
            new AssetCategory { SiteId = site.SiteId, CategoryName = "Havuz", Icon = "water" },
            new AssetCategory { SiteId = site.SiteId, CategoryName = "Peyzaj", Icon = "tree" },
            new AssetCategory { SiteId = site.SiteId, CategoryName = "Teknik Ekipman", Icon = "tool" },
            new AssetCategory { SiteId = site.SiteId, CategoryName = "Araç", Icon = "car" }
        };
        db.AssetCategories.AddRange(assetCategories);
        await db.SaveChangesAsync();

        var assetDefs = new (string Name, int Cat, string Location, decimal Price, int WarrantyYears)[]
        {
            ("Güvenlik Kamera Sistemi", 0, "Site Girişi", 185_000m, 3),
            ("Bariyer Sistemi", 0, "Ana Giriş", 95_000m, 2),
            ("Havuz Motoru 1", 1, "Havuz Dairesi", 42_000m, 2),
            ("Havuz Motoru 2", 1, "Havuz Dairesi", 42_000m, 2),
            ("Havuz Filtre Ünitesi", 1, "Havuz Dairesi", 65_000m, 3),
            ("Jeneratör 100 kVA", 3, "Teknik Oda", 320_000m, 5),
            ("Sulama Sistemi", 2, "Tüm Site", 140_000m, 3),
            ("Çim Biçme Traktörü", 2, "Peyzaj Deposu", 88_000m, 2),
            ("Servis Aracı", 4, "Otopark", 950_000m, 4),
            ("Güvenlik Aracı", 4, "Otopark", 720_000m, 4),
            ("Yangın Pompası", 3, "Teknik Oda", 110_000m, 4),
            ("Asansör Bakım Sistemi", 3, "Ortak Alan", 210_000m, 3),
            ("Aydınlatma Panosu", 3, "Ana Bina", 48_000m, 3),
            ("Posta Kutuları", 3, "Giriş", 25_000m, 2),
            ("Çocuk Parkı Ekipmanları", 2, "Park Alanı", 175_000m, 2)
        };
        var assets = new List<Asset>();
        for (var i = 0; i < assetDefs.Length; i++)
        {
            var def = assetDefs[i];
            assets.Add(new Asset
            {
                SiteId = site.SiteId, AssetCategoryId = assetCategories[def.Cat].AssetCategoryId,
                AssetCode = $"DM-{i + 1:000}", AssetName = def.Name, Location = def.Location,
                SerialNumber = $"SN{rnd.Next(100000, 999999)}", PurchaseDate = today.AddYears(-rnd.Next(1, 5)),
                PurchaseAmount = def.Price, WarrantyEndDate = today.AddYears(def.WarrantyYears),
                Status = def.Name.Contains("Motor") ? AssetStatus.UnderMaintenance : AssetStatus.Active,
                AssignedEmployeeId = employees[rnd.Next(employees.Count)].EmployeeId
            });
        }
        db.Assets.AddRange(assets);
        await db.SaveChangesAsync();

        var plans = new List<MaintenancePlan>();
        for (var i = 0; i < assets.Count; i += 2)
        {
            plans.Add(new MaintenancePlan
            {
                SiteId = site.SiteId, AssetId = assets[i].AssetId,
                Title = $"{assets[i].AssetName} periyodik bakım", PeriodicityDays = i % 4 == 0 ? 90 : 180,
                StartDate = today.AddMonths(-6), LastMaintenanceDate = today.AddDays(-rnd.Next(20, 120)),
                NextMaintenanceDate = today.AddDays(rnd.Next(-10, 40)), EstimatedCost = 5_000 + rnd.Next(0, 20) * 1000,
                Vendor = new[] { "Teknik Servis A.Ş.", "HavuzPro", "Asansör Bakım Ltd." }[rnd.Next(3)], IsActive = true
            });
        }
        db.MaintenancePlans.AddRange(plans);
        await db.SaveChangesAsync();

        var records = plans.Take(8).Select(p => new MaintenanceRecord
        {
            SiteId = site.SiteId, AssetId = p.AssetId, MaintenancePlanId = p.MaintenancePlanId,
            MaintenanceDate = p.LastMaintenanceDate ?? today.AddDays(-30), Description = "Periyodik bakım tamamlandı.",
            Cost = p.EstimatedCost, Vendor = p.Vendor, PerformedBy = employees[rnd.Next(employees.Count)].FullName
        }).ToList();
        db.MaintenanceRecords.AddRange(records);
        await db.SaveChangesAsync();

        // ---------- Talepler ----------
        var ticketCategories = new[]
        {
            ("Elektrik", "#faad14"), ("Peyzaj", "#52c41a"), ("Güvenlik", "#f5222d"),
            ("Havuz", "#13c2c2"), ("Temizlik", "#722ed1"), ("Diğer", "#8c8c8c")
        }.Select(x => new TicketCategory { SiteId = site.SiteId, Name = x.Item1, Color = x.Item2 }).ToList();
        db.TicketCategories.AddRange(ticketCategories);
        await db.SaveChangesAsync();

        var ticketTitles = new[]
        {
            ("Sokak lambası yanmıyor", 0, TicketPriority.Normal), ("Çimlerin biçilmesi gerekiyor", 1, TicketPriority.Low),
            ("Havuz suyu bulanık", 3, TicketPriority.High), ("Ortak alan temizliği yetersiz", 4, TicketPriority.Normal),
            ("Giriş kapısı sensörü arızalı", 2, TicketPriority.High), ("Bahçe sulama sistemi çalışmıyor", 1, TicketPriority.Normal),
            ("Asansör ses yapıyor", 0, TicketPriority.Urgent), ("Çöp konteyneri taşmış", 4, TicketPriority.Normal),
            ("Park alanı aydınlatması arızalı", 0, TicketPriority.Low), ("Havuz şezlongları kırık", 3, TicketPriority.Normal),
            ("Site girişinde hız ihlali", 2, TicketPriority.High), ("Jeneratör test çalışması talebi", 5, TicketPriority.Low)
        };
        var tickets = new List<Ticket>();
        for (var i = 0; i < ticketTitles.Length; i++)
        {
            var (title, cat, priority) = ticketTitles[i];
            var villa = villas[rnd.Next(villas.Count)];
            var status = i switch
            {
                < 3 => TicketStatus.Open,
                < 5 => TicketStatus.Assigned,
                < 8 => TicketStatus.InProgress,
                < 11 => TicketStatus.Completed,
                _ => TicketStatus.Cancelled
            };
            var openDate = now.AddDays(-rnd.Next(1, 45)).AddHours(-rnd.Next(0, 12));
            tickets.Add(new Ticket
            {
                SiteId = site.SiteId, VillaId = villa.VillaId, TicketCategoryId = ticketCategories[cat].TicketCategoryId,
                TicketNo = $"TAL-{now:yyyy}-{i + 1:00000}", Title = title,
                Description = $"{villa.VillaNo} numaralı villa sakininden gelen talep: {title}. Detaylar için iletişime geçilebilir.",
                Status = status, Priority = priority, OpenDate = openDate,
                ClosedDate = status is TicketStatus.Completed or TicketStatus.Cancelled ? openDate.AddDays(rnd.Next(1, 6)) : null,
                AssignedEmployeeId = status == TicketStatus.Open ? null : employees[rnd.Next(2, 6)].EmployeeId,
                SatisfactionRating = status == TicketStatus.Completed ? rnd.Next(3, 6) : null
            });
        }
        db.Tickets.AddRange(tickets);
        await db.SaveChangesAsync();

        var histories = new List<TicketHistory>();
        foreach (var t in tickets)
        {
            histories.Add(new TicketHistory
            {
                SiteId = site.SiteId, TicketId = t.TicketId, Action = "Oluşturuldu",
                NewStatus = TicketStatus.Open, Note = "Talep sakin tarafından oluşturuldu.", CreatedDate = t.OpenDate
            });
            if (t.Status != TicketStatus.Open)
            {
                histories.Add(new TicketHistory
                {
                    SiteId = site.SiteId, TicketId = t.TicketId, Action = "Atama yapıldı", OldStatus = TicketStatus.Open,
                    NewStatus = TicketStatus.Assigned, Note = "İlgili personel atandı.", CreatedDate = t.OpenDate.AddHours(2)
                });
            }
            if (t.Status is TicketStatus.InProgress or TicketStatus.Completed or TicketStatus.Cancelled)
            {
                histories.Add(new TicketHistory
                {
                    SiteId = site.SiteId, TicketId = t.TicketId, Action = "Durum değişti",
                    OldStatus = TicketStatus.Assigned, NewStatus = t.Status,
                    Note = t.Status == TicketStatus.Completed ? "İşlem tamamlandı." : "Süreç devam ediyor.",
                    CreatedDate = t.OpenDate.AddDays(1)
                });
            }
        }
        db.TicketHistories.AddRange(histories);

        // ---------- Personel izin / avans ----------
        var leaveRequests = new List<LeaveRequest>();
        for (var i = 0; i < 6; i++)
        {
            var employee = employees[rnd.Next(employees.Count)];
            var type = leaveTypes[rnd.Next(leaveTypes.Length)];
            var start = today.AddDays(rnd.Next(-10, 25));
            leaveRequests.Add(new LeaveRequest
            {
                SiteId = site.SiteId, EmployeeId = employee.EmployeeId, LeaveTypeId = type.LeaveTypeId,
                StartDate = start, EndDate = start.AddDays(rnd.Next(1, 5)),
                DayCount = rnd.Next(2, 6), Reason = "Ailevi nedenler",
                Status = i < 3 ? LeaveStatus.Pending : i < 5 ? LeaveStatus.Approved : LeaveStatus.Rejected,
                ApprovedDate = i < 3 ? null : today.AddDays(-2), ApprovedUserId = i < 3 ? null : 1
            });
        }
        db.LeaveRequests.AddRange(leaveRequests);

        var advances = new List<AdvanceRequest>();
        for (var i = 0; i < 5; i++)
        {
            var employee = employees[rnd.Next(employees.Count)];
            advances.Add(new AdvanceRequest
            {
                SiteId = site.SiteId, EmployeeId = employee.EmployeeId, RequestDate = today.AddDays(-rnd.Next(1, 40)),
                Amount = 5_000 + rnd.Next(0, 15) * 1000, Reason = "Özel ihtiyaç", InstallmentCount = rnd.Next(1, 5),
                Status = i < 2 ? AdvanceStatus.Pending : i < 4 ? AdvanceStatus.Approved : AdvanceStatus.Paid,
                ApprovedDate = i < 2 ? null : today.AddDays(-rnd.Next(1, 30))
            });
        }
        db.AdvanceRequests.AddRange(advances);

        // ---------- Duyurular ----------
        var announcements = new List<Announcement>
        {
            new() { SiteId = site.SiteId, Title = "Aylık Aidat Ödemeleri Hakkında", Type = AnnouncementType.Finance, Target = AnnouncementTarget.All, IsPinned = true,
                Content = "Değerli sakinlerimiz, aylık aidat ödemelerinizi ayın 10'una kadar kasa veya banka hesabımıza yapabilirsiniz. Gecikme durumunda yasal faiz uygulanacaktır.", PublishDate = now.AddDays(-3), CreatedByUserId = 1 },
            new() { SiteId = site.SiteId, Title = "Havuz Bakım Çalışması", Type = AnnouncementType.Maintenance, Target = AnnouncementTarget.All,
                Content = "Havuzumuz 2 gün süreyle bakım çalışması nedeniyle kapalı olacaktır. Anlayışınız için teşekkür ederiz.", PublishDate = now.AddDays(-7), ExpireDate = now.AddDays(7) },
            new() { SiteId = site.SiteId, Title = "Site Genel Kurul Toplantısı", Type = AnnouncementType.Event, Target = AnnouncementTarget.Owners, IsPinned = true,
                Content = "2026 yılı olağan genel kurul toplantısı 15 Haziran saat 19:00'da sosyal tesiste yapılacaktır. Tüm maliklerimizin katılımı rica olunur.", PublishDate = now.AddDays(-10) },
            new() { SiteId = site.SiteId, Title = "Kış Dönemi Güvenlik Tedbirleri", Type = AnnouncementType.Info, Target = AnnouncementTarget.All,
                Content = "Kış aylarında ziyaretçi kayıt sistemi daha titiz uygulanacaktır. Ziyaretçilerinizi önceden güvenliğe bildirmenizi rica ederiz.", PublishDate = now.AddDays(-20) },
            new() { SiteId = site.SiteId, Title = "Peyzaj Düzenlemesi Tamamlandı", Type = AnnouncementType.Info, Target = AnnouncementTarget.Tenants,
                Content = "Ortak alanlarda yapılan peyzaj düzenlemesi tamamlanmıştır. Yeni yeşil alanları korumanızı rica ederiz.", PublishDate = now.AddDays(-14) },
            new() { SiteId = site.SiteId, Title = "Su Kesintisi Bilgilendirmesi", Type = AnnouncementType.Warning, Target = AnnouncementTarget.All,
                Content = "İSKİ çalışması nedeniyle 12 Mayıs saat 10:00-16:00 arasında su kesintisi yaşanacaktır.", PublishDate = now.AddDays(-30), ExpireDate = now.AddDays(-28) }
        };
        db.Announcements.AddRange(announcements);
        await db.SaveChangesAsync();

        // ---------- Doküman / bildirim şablonları ----------
        var folder = new DocumentFolder { SiteId = site.SiteId, Name = "Yönetim Evrakları" };
        db.DocumentFolders.Add(folder);
        db.NotificationTemplates.AddRange(
            new NotificationTemplate { SiteId = site.SiteId, Code = "AIDAT_HATIRLATMA", Name = "Aidat Hatırlatma", Channel = "InApp", Subject = "Aidat ödeme hatırlatması", Body = "Sayın sakinimiz, {{period}} dönemi aidat borcunuz bulunmaktadır." },
            new NotificationTemplate { SiteId = site.SiteId, Code = "TALEP_DURUM", Name = "Talep Durum Bildirimi", Channel = "InApp", Subject = "Talebiniz güncellendi", Body = "{{ticketNo}} numaralı talebinizin durumu {{status}} olarak güncellendi." },
            new NotificationTemplate { SiteId = site.SiteId, Code = "DUYURU", Name = "Yeni Duyuru", Channel = "InApp", Subject = "Yeni duyuru", Body = "{{title}} başlıklı yeni bir duyuru yayınlandı." }
        );
        await db.SaveChangesAsync();

        // ---------- Kullanıcılar ----------
        var portalOwner = owners[0];
        var portalTenant = tenants.FirstOrDefault();
        var users = new List<User>
        {
            new() { SiteId = site.SiteId, FullName = "Sistem Yöneticisi", Email = "admin@villasite360.com", UserName = "admin", PasswordHash = hasher.Hash("Admin123!"), IsActive = true },
            new() { SiteId = site.SiteId, FullName = "Ahmet Yılmaz", Email = "baskan@villasite360.com", UserName = "baskan", PasswordHash = hasher.Hash("Baskan123!"), IsActive = true },
            new() { SiteId = site.SiteId, FullName = "Murat Yıldız", Email = "yonetici@villasite360.com", UserName = "yonetici", PasswordHash = hasher.Hash("Yonetici123!"), IsActive = true },
            new() { SiteId = site.SiteId, FullName = "Gökhan Bulut", Email = "muhasebe@villasite360.com", UserName = "muhasebe", PasswordHash = hasher.Hash("Muhasebe123!"), IsActive = true },
            new() { SiteId = site.SiteId, FullName = "Hakan Kurt", Email = "guvenlik@villasite360.com", UserName = "guvenlik", PasswordHash = hasher.Hash("Guvenlik123!"), IsActive = true },
            new() { SiteId = site.SiteId, FullName = portalOwner.FullName, Email = "malik@villasite360.com", UserName = "malik", PasswordHash = hasher.Hash("Malik123!"), IsActive = true, OwnerId = portalOwner.OwnerId, VillaId = villas[0].VillaId },
            new() { SiteId = site.SiteId, FullName = portalTenant?.FullName ?? "Kiracı", Email = "kiraci@villasite360.com", UserName = "kiraci", PasswordHash = hasher.Hash("Kiraci123!"), IsActive = true, TenantId = portalTenant?.TenantId, VillaId = villaTenants[0].VillaId },
            new() { SiteId = site2.SiteId, FullName = "Elif Demir", Email = "marmara@villasite360.com", UserName = "marmara", PasswordHash = hasher.Hash("Marmara123!"), IsActive = true }
        };
        db.Users.AddRange(users);
        await db.SaveChangesAsync();

        var userRoles = new List<UserRole>
        {
            new() { UserId = users[0].UserId, RoleId = roleMap["SuperAdmin"].RoleId },
            new() { UserId = users[1].UserId, RoleId = roleMap["SitePresident"].RoleId },
            new() { UserId = users[2].UserId, RoleId = roleMap["SiteManager"].RoleId },
            new() { UserId = users[3].UserId, RoleId = roleMap["Accounting"].RoleId },
            new() { UserId = users[4].UserId, RoleId = roleMap["Security"].RoleId },
            new() { UserId = users[5].UserId, RoleId = roleMap["Owner"].RoleId },
            new() { UserId = users[6].UserId, RoleId = roleMap["Tenant"].RoleId },
            new() { UserId = users[7].UserId, RoleId = roleMap["SiteManager"].RoleId }
        };
        db.UserRoles.AddRange(userRoles);

        db.Notifications.AddRange(
            new Notification { SiteId = site.SiteId, UserId = users[2].UserId, Title = "Gecikmiş aidatlar", Message = "60 villada vadesi geçmiş aidat bulunuyor.", Type = NotificationType.Warning, Link = "/dues?onlyOverdue=true" },
            new Notification { SiteId = site.SiteId, UserId = users[2].UserId, Title = "Yaklaşan bakım", Message = "Havuz motoru bakım tarihi yaklaşıyor.", Type = NotificationType.Info, Link = "/assets" },
            new Notification { SiteId = site.SiteId, UserId = users[3].UserId, Title = "Yeni tahsilatlar", Message = "Bugün yeni tahsilatlar kaydedildi.", Type = NotificationType.Success, Link = "/collections" }
        );
        await db.SaveChangesAsync();

        logger?.LogInformation("Örnek veri oluşturuldu: {Villa} villa, {Due} borç, {Collection} tahsilat.",
            villas.Count, dues.Count + extraDues.Count, collections.Count);
    }
}
