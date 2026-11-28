namespace VillaSite360.Application.Common;

/// <summary>Uygulama genelinde kullanılan izin kodları.</summary>
public static class PermissionCatalog
{
    public const string DashboardView = "dashboard.view";
    public const string VillasRead = "villas.read";
    public const string VillasWrite = "villas.write";
    public const string OwnersRead = "owners.read";
    public const string OwnersWrite = "owners.write";
    public const string TenantsRead = "tenants.read";
    public const string TenantsWrite = "tenants.write";
    public const string AccountsRead = "accounts.read";
    public const string DuesRead = "dues.read";
    public const string DuesWrite = "dues.write";
    public const string CollectionsRead = "collections.read";
    public const string CollectionsWrite = "collections.write";
    public const string FinanceRead = "finance.read";
    public const string FinanceWrite = "finance.write";
    public const string EmployeesRead = "employees.read";
    public const string EmployeesWrite = "employees.write";
    public const string AssetsRead = "assets.read";
    public const string AssetsWrite = "assets.write";
    public const string TicketsRead = "tickets.read";
    public const string TicketsWrite = "tickets.write";
    public const string AnnouncementsRead = "announcements.read";
    public const string AnnouncementsWrite = "announcements.write";
    public const string DocumentsRead = "documents.read";
    public const string DocumentsWrite = "documents.write";
    public const string ReportsView = "reports.view";
    public const string SettingsManage = "settings.manage";
    public const string UsersManage = "users.manage";
    public const string AuditView = "audit.view";
    public const string PortalAccess = "portal.access";
    public const string SiteAdmin = "site.admin";

    public static readonly (string Code, string Name, string Group)[] All =
    {
        (DashboardView, "Dashboard görüntüleme", "Genel"),
        (VillasRead, "Villa listeleme/görüntüleme", "Site"),
        (VillasWrite, "Villa oluşturma/düzenleme", "Site"),
        (OwnersRead, "Malik listeleme", "Sakinler"),
        (OwnersWrite, "Malik işlemleri", "Sakinler"),
        (TenantsRead, "Kiracı listeleme", "Sakinler"),
        (TenantsWrite, "Kiracı işlemleri", "Sakinler"),
        (AccountsRead, "Cari hesap/ekstre görüntüleme", "Finans"),
        (DuesRead, "Borç listeleme", "Finans"),
        (DuesWrite, "Borç/aidat üretimi", "Finans"),
        (CollectionsRead, "Tahsilat listeleme", "Finans"),
        (CollectionsWrite, "Tahsilat işlemleri", "Finans"),
        (FinanceRead, "Gelir-gider/kasa-banka görüntüleme", "Finans"),
        (FinanceWrite, "Gelir-gider/kasa-banka işlemleri", "Finans"),
        (EmployeesRead, "Personel görüntüleme", "İnsan Kaynakları"),
        (EmployeesWrite, "Personel işlemleri", "İnsan Kaynakları"),
        (AssetsRead, "Demirbaş/bakım görüntüleme", "Operasyon"),
        (AssetsWrite, "Demirbaş/bakım işlemleri", "Operasyon"),
        (TicketsRead, "Talep görüntüleme", "Operasyon"),
        (TicketsWrite, "Talep işlemleri", "Operasyon"),
        (AnnouncementsRead, "Duyuru görüntüleme", "İletişim"),
        (AnnouncementsWrite, "Duyuru işlemleri", "İletişim"),
        (DocumentsRead, "Doküman görüntüleme", "Doküman"),
        (DocumentsWrite, "Doküman yükleme/yönetme", "Doküman"),
        (ReportsView, "Raporlar", "Raporlama"),
        (SettingsManage, "Site ayarları", "Yönetim"),
        (UsersManage, "Kullanıcı ve rol yönetimi", "Yönetim"),
        (AuditView, "Denetim kayıtları", "Yönetim"),
        (PortalAccess, "Malik/kiracı portalı", "Portal"),
        (SiteAdmin, "Site yönetimi (tam yetki)", "Yönetim")
    };

    public static readonly Dictionary<string, string[]> RoleDefaults = new()
    {
        ["SuperAdmin"] = All.Select(x => x.Code).ToArray(),
        ["SitePresident"] = new[]
        {
            DashboardView, VillasRead, VillasWrite, OwnersRead, OwnersWrite, TenantsRead, TenantsWrite,
            AccountsRead, DuesRead, DuesWrite, CollectionsRead, CollectionsWrite, FinanceRead,
            EmployeesRead, AssetsRead, TicketsRead, TicketsWrite, AnnouncementsRead, AnnouncementsWrite,
            DocumentsRead, DocumentsWrite, ReportsView, SettingsManage, UsersManage, AuditView, SiteAdmin
        },
        ["SiteManager"] = new[]
        {
            DashboardView, VillasRead, VillasWrite, OwnersRead, OwnersWrite, TenantsRead, TenantsWrite,
            AccountsRead, DuesRead, CollectionsRead, FinanceRead, EmployeesRead, EmployeesWrite,
            AssetsRead, AssetsWrite, TicketsRead, TicketsWrite, AnnouncementsRead, AnnouncementsWrite,
            DocumentsRead, DocumentsWrite, ReportsView, SettingsManage, UsersManage
        },
        ["Accounting"] = new[]
        {
            DashboardView, VillasRead, OwnersRead, TenantsRead, AccountsRead, DuesRead, DuesWrite,
            CollectionsRead, CollectionsWrite, FinanceRead, FinanceWrite, ReportsView, DocumentsRead
        },
        ["Security"] = new[]
        {
            DashboardView, VillasRead, OwnersRead, TenantsRead, TicketsRead, TicketsWrite, DocumentsRead
        },
        ["Owner"] = new[] { DashboardView, PortalAccess, VillasRead, AccountsRead, DuesRead, AnnouncementsRead, TicketsRead, TicketsWrite, DocumentsRead },
        ["Tenant"] = new[] { DashboardView, PortalAccess, VillasRead, AccountsRead, DuesRead, AnnouncementsRead, TicketsRead, TicketsWrite, DocumentsRead }
    };
}
