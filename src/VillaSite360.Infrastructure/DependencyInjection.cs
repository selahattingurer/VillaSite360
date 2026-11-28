using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.Accounts;
using VillaSite360.Application.Features.Assets;
using VillaSite360.Application.Features.Auth;
using VillaSite360.Application.Features.Branding;
using VillaSite360.Application.Features.Collections;
using VillaSite360.Application.Features.Communications;
using VillaSite360.Application.Features.Dashboard;
using VillaSite360.Application.Features.Documents;
using VillaSite360.Application.Features.Dues;
using VillaSite360.Application.Features.Finance;
using VillaSite360.Application.Features.Hr;
using VillaSite360.Application.Features.Reports;
using VillaSite360.Application.Features.Residents;
using VillaSite360.Application.Features.Settings;
using VillaSite360.Application.Features.Integrations;
using VillaSite360.Application.Features.SiteMap;
using VillaSite360.Infrastructure.Integrations;
using VillaSite360.Application.Features.Tickets;
using VillaSite360.Application.Features.Villas;
using VillaSite360.Infrastructure.Persistence;
using VillaSite360.Infrastructure.Security;
using VillaSite360.Infrastructure.Storage;

namespace VillaSite360.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"] ?? "Sqlite";
        var connectionString = configuration.GetConnectionString("Default") ?? "Data Source=villasite360.db";

        services.AddDbContext<ApplicationDbContext>(options =>
        {
            if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
                options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(3));
            else
                options.UseSqlite(connectionString);
        });

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ISiteBrandingService, SiteBrandingService>();
        services.AddScoped<IVillaService, VillaService>();
        services.AddScoped<IResidentService, ResidentService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IDueService, DueService>();
        services.AddScoped<ICollectionService, CollectionService>();
        services.AddScoped<IFinanceService, FinanceService>();
        services.AddScoped<IHrService, HrService>();
        services.AddScoped<IAssetService, AssetService>();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<IAnnouncementService, AnnouncementService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<ISiteMapService, SiteMapService>();
        services.AddScoped<ISiteMapDesignerService, SiteMapDesignerService>();

        services.AddMemoryCache();
        services.AddHttpClient("external", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(18);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("VillaSite360/1.0");
        });
        services.AddScoped<IExternalDataService, ExternalDataService>();
        services.AddScoped<IFileStorage>(sp =>
            new LocalFileStorage(sp.GetRequiredService<Microsoft.Extensions.Hosting.IHostEnvironment>()));

        return services;
    }
}
