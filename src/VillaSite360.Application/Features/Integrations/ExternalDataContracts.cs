namespace VillaSite360.Application.Features.Integrations;

public record CurrencyRateDto(string Code, string Name, decimal? Buy, decimal? Sell);
public record CurrencySnapshotDto(string Source, DateTime? Date, string? BulletinNo,
    IReadOnlyList<CurrencyRateDto> Rates, bool IsLive);

public record WeatherDayDto(string Date, string DayLabel, int Code, string Condition, string Icon,
    double Min, double Max);
public record WeatherSnapshotDto(string City, string? District, double Latitude, double Longitude,
    double Temperature, double ApparentTemperature, int Humidity, double WindSpeed,
    int Code, string Condition, string Icon, IReadOnlyList<WeatherDayDto> Daily,
    DateTime UpdatedAt, bool IsLive);

public record NewsItemDto(string Title, string Link, string Source, DateTime? PublishedAt, string? Summary);
public record NewsSnapshotDto(IReadOnlyList<NewsItemDto> Items, DateTime UpdatedAt, bool IsLive);

public record DashboardPulseDto(CurrencySnapshotDto Currency, WeatherSnapshotDto Weather,
    NewsSnapshotDto News, DateTime GeneratedAt);

public record GeoLookupDto(double Latitude, double Longitude, string? Name, string? DisplayName);

/// <summary>Dış servislerden (TCMB, Open-Meteo, RSS) günlük veri sağlar. Hata durumunda örnek veri döner.</summary>
public interface IExternalDataService
{
    Task<DashboardPulseDto> GetDashboardPulseAsync(long? siteId, bool force, CancellationToken ct = default);
    Task<GeoLookupDto?> GeocodeQueryAsync(string query, CancellationToken ct = default);
    void InvalidateWeatherCache(long siteId);
}
