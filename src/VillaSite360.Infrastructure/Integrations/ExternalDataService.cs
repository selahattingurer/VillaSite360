using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using VillaSite360.Application.Common;
using VillaSite360.Application.Features.Integrations;
using VillaSite360.Domain.Entities;

namespace VillaSite360.Infrastructure.Integrations;

/// <summary>
/// Anahtarsız (keyless) dış servisler:
/// - TCMB günlük döviz kurları (XML)
/// - Open-Meteo hava durumu + geocoding
/// - RSS/Atom haber akışları
/// Tüm çağrılar bellek içi cache ile korunur, hata durumunda örnek veri döner.
/// </summary>
public sealed class ExternalDataService : IExternalDataService
{
    private const string ClientName = "external";

    private static readonly (string Code, string Name, decimal Buy, decimal Sell)[] CurrencyFallback =
    {
        ("USD", "ABD DOLARI", 50.60m, 50.70m),
        ("EUR", "EURO", 58.45m, 58.62m),
        ("GBP", "İNGİLİZ STERLİNİ", 66.90m, 67.15m),
    };

    private readonly IHttpClientFactory _httpFactory;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _config;
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;
    private readonly ILogger<ExternalDataService> _logger;

    public ExternalDataService(IHttpClientFactory httpFactory, IMemoryCache cache, IConfiguration config,
        IApplicationDbContext db, ICurrentUser user, ILogger<ExternalDataService> logger)
    {
        _httpFactory = httpFactory;
        _cache = cache;
        _config = config;
        _db = db;
        _user = user;
        _logger = logger;
    }

    private TimeSpan CacheTtl => TimeSpan.FromMinutes(_config.GetValue<int?>("Integrations:CacheMinutes") ?? 15);
    private HttpClient Client => _httpFactory.CreateClient(ClientName);

    private static string WeatherCacheKey(long siteId) => $"integrations:weather:{siteId}";

    public void InvalidateWeatherCache(long siteId) => _cache.Remove(WeatherCacheKey(siteId));

    public async Task<DashboardPulseDto> GetDashboardPulseAsync(long? siteId, bool force, CancellationToken ct = default)
    {
        var resolvedSiteId = Scope.SiteId(siteId, _user);
        var site = await _db.Sites.AsNoTracking().FirstOrDefaultAsync(s => s.SiteId == resolvedSiteId, ct);

        if (force)
        {
            _cache.Remove("integrations:currency");
            _cache.Remove("integrations:news");
            _cache.Remove(WeatherCacheKey(resolvedSiteId));
        }

        var currencyTask = GetCurrencyAsync(ct);
        var weatherTask = GetWeatherAsync(site, resolvedSiteId, ct);
        var newsTask = GetNewsAsync(ct);
        await Task.WhenAll(currencyTask, weatherTask, newsTask);

        return new DashboardPulseDto(await currencyTask, await weatherTask, await newsTask, DateTime.Now);
    }

    // ---------------- DÖVİZ (TCMB) ----------------
    private async Task<CurrencySnapshotDto> GetCurrencyAsync(CancellationToken ct)
    {
        const string key = "integrations:currency";
        if (_cache.TryGetValue(key, out CurrencySnapshotDto? cached) && cached is not null) return cached;

        try
        {
            var snapshot = await FetchCurrencyAsync(ct);
            _cache.Set(key, snapshot, CacheTtl);
            return snapshot;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "TCMB döviz kurları alınamadı, örnek veri kullanılıyor.");
            var fallback = FallbackCurrency();
            _cache.Set(key, fallback, TimeSpan.FromMinutes(2));
            return fallback;
        }
    }

    private async Task<CurrencySnapshotDto> FetchCurrencyAsync(CancellationToken ct)
    {
        var url = _config["Integrations:Currency:Url"] ?? "https://www.tcmb.gov.tr/kurlar/today.xml";
        var codes = _config.GetSection("Integrations:Currency:Codes").Get<string[]>() ?? new[] { "USD", "EUR", "GBP" };

        var xml = await Client.GetStringAsync(url, ct);
        var doc = XDocument.Parse(xml);
        var root = doc.Root ?? throw new InvalidOperationException("TCMB XML kökü okunamadı.");

        var dateRaw = root.Attribute("Tarih")?.Value;
        DateTime? date = DateTime.TryParseExact(dateRaw, "dd.MM.yyyy", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var parsed) ? parsed : null;
        var bulletin = root.Attribute("Bulten_No")?.Value;

        var rates = new List<CurrencyRateDto>();
        foreach (var code in codes)
        {
            var currency = root.Elements("Currency")
                .FirstOrDefault(e => string.Equals((string?)e.Attribute("Kod"), code, StringComparison.OrdinalIgnoreCase));
            if (currency is null) continue;

            var unit = int.TryParse(currency.Element("Unit")?.Value, out var u) && u > 0 ? u : 1;
            decimal? buy = ParseDecimal(currency.Element("ForexBuying")?.Value) is { } b ? b / unit : null;
            decimal? sell = ParseDecimal(currency.Element("ForexSelling")?.Value) is { } s ? s / unit : null;
            var name = currency.Element("Isim")?.Value?.Trim() ?? code;
            rates.Add(new CurrencyRateDto(code, name, buy, sell));
        }

        if (rates.Count == 0) throw new InvalidOperationException("TCMB yanıtında beklenen kurlar bulunamadı.");
        return new CurrencySnapshotDto("TCMB", date, bulletin, rates, true);
    }

    private static CurrencySnapshotDto FallbackCurrency()
        => new("Örnek veri", DateTime.Today, null,
            CurrencyFallback.Select(x => new CurrencyRateDto(x.Code, x.Name, x.Buy, x.Sell)).ToList(), false);

    private static decimal? ParseDecimal(string? value)
        => decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var result) ? result : null;

    // ---------------- ADRES -> KOORDİNAT (Nominatim) ----------------
    public async Task<GeoLookupDto?> GeocodeQueryAsync(string query, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return null;
        var normalized = query.Trim();
        var key = $"integrations:geocode:{normalized.ToLowerInvariant()}";
        if (_cache.TryGetValue(key, out GeoLookupDto? cached) && cached is not null) return cached;

        try
        {
            var url = "https://nominatim.openstreetmap.org/search?format=jsonv2&limit=1&accept-language=tr&q="
                      + Uri.EscapeDataString(normalized);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd("VillaSite360/1.0 (info@villasite360.local)");
            using var response = await Client.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0) return null;
            var first = doc.RootElement[0];
            if (!first.TryGetProperty("lat", out var latEl) || !first.TryGetProperty("lon", out var lonEl)) return null;
            var lat = double.Parse(latEl.GetString() ?? "0", CultureInfo.InvariantCulture);
            var lon = double.Parse(lonEl.GetString() ?? "0", CultureInfo.InvariantCulture);
            var display = first.TryGetProperty("display_name", out var displayEl) ? displayEl.GetString() : null;
            var name = first.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : null;
            var result = new GeoLookupDto(lat, lon, name, display);
            _cache.Set(key, result, TimeSpan.FromDays(7));
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Adres geocode edilemedi: {Query}", normalized);
            return null;
        }
    }

    // ---------------- HAVA DURUMU (Open-Meteo) ----------------
    private async Task<WeatherSnapshotDto> GetWeatherAsync(Site? site, long siteId, CancellationToken ct)
    {
        var key = WeatherCacheKey(siteId);
        if (_cache.TryGetValue(key, out WeatherSnapshotDto? cached) && cached is not null) return cached;

        try
        {
            var snapshot = await FetchWeatherAsync(site, ct);
            _cache.Set(key, snapshot, TimeSpan.FromMinutes(20));
            return snapshot;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Hava durumu alınamadı, örnek veri kullanılıyor.");
            var fallback = FallbackWeather(site);
            _cache.Set(key, fallback, TimeSpan.FromMinutes(3));
            return fallback;
        }
    }

    private async Task<WeatherSnapshotDto> FetchWeatherAsync(Site? site, CancellationToken ct)
    {
        double latitude = 41.0082, longitude = 28.9784;
        var city = string.IsNullOrWhiteSpace(site?.City) ? "İstanbul" : site!.City!;
        var district = site?.District;

        if (site?.Latitude is { } lat && site.Longitude is { } lon)
        {
            latitude = lat;
            longitude = lon;
        }
        else
        {
            var geo = await GeocodeAsync(city, district, ct);
            if (geo is not null)
            {
                latitude = geo.Latitude;
                longitude = geo.Longitude;
                city = geo.Name ?? city;
            }
        }

        var url = (_config["Integrations:Weather:ForecastUrl"] ?? "https://api.open-meteo.com/v1/forecast")
                  + $"?latitude={latitude.ToString(CultureInfo.InvariantCulture)}"
                  + $"&longitude={longitude.ToString(CultureInfo.InvariantCulture)}"
                  + "&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m"
                  + "&daily=weather_code,temperature_2m_max,temperature_2m_min"
                  + "&timezone=Europe%2FIstanbul&forecast_days=5";

        var json = await Client.GetStringAsync(url, ct);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var current = root.GetProperty("current");
        var daily = root.GetProperty("daily");

        var times = daily.GetProperty("time").EnumerateArray().Select(x => x.GetString() ?? "").ToList();
        var codes = daily.GetProperty("weather_code").EnumerateArray().Select(x => x.GetInt32()).ToList();
        var maxs = daily.GetProperty("temperature_2m_max").EnumerateArray().Select(x => x.GetDouble()).ToList();
        var mins = daily.GetProperty("temperature_2m_min").EnumerateArray().Select(x => x.GetDouble()).ToList();

        var culture = new CultureInfo("tr-TR");
        var days = new List<WeatherDayDto>();
        for (var i = 0; i < times.Count; i++)
        {
            var date = DateTime.TryParse(times[i], CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
                ? parsed
                : DateTime.Today.AddDays(i);
            var (condition, icon) = DescribeWeather(codes.ElementAtOrDefault(i));
            days.Add(new WeatherDayDto(date.ToString("yyyy-MM-dd"),
                i == 0 ? "Bugün" : date.ToString("ddd", culture),
                codes.ElementAtOrDefault(i), condition, icon,
                Math.Round(mins.ElementAtOrDefault(i), 1), Math.Round(maxs.ElementAtOrDefault(i), 1)));
        }

        var code = current.GetProperty("weather_code").GetInt32();
        var (currentCondition, currentIcon) = DescribeWeather(code);
        return new WeatherSnapshotDto(city, district, Math.Round(latitude, 4), Math.Round(longitude, 4),
            Math.Round(current.GetProperty("temperature_2m").GetDouble(), 1),
            Math.Round(current.GetProperty("apparent_temperature").GetDouble(), 1),
            current.GetProperty("relative_humidity_2m").GetInt32(),
            Math.Round(current.GetProperty("wind_speed_10m").GetDouble(), 1),
            code, currentCondition, currentIcon, days, DateTime.Now, true);
    }

    private async Task<GeoPoint?> GeocodeAsync(string city, string? district, CancellationToken ct)
    {
        var query = string.Join(" ", new[] { district, city }.Where(x => !string.IsNullOrWhiteSpace(x)));
        if (string.IsNullOrWhiteSpace(query)) return null;
        var key = $"integrations:geo:{query.ToLowerInvariant()}";
        if (_cache.TryGetValue(key, out GeoPoint? cached) && cached is not null) return cached;

        try
        {
            var baseUrl = _config["Integrations:Weather:GeocodeUrl"] ?? "https://geocoding-api.open-meteo.com/v1/search";
            var url = $"{baseUrl}?name={Uri.EscapeDataString(query)}&count=1&language=tr&format=json";
            var json = await Client.GetStringAsync(url, ct);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("results", out var results) && results.GetArrayLength() > 0)
            {
                var first = results[0];
                var point = new GeoPoint(first.GetProperty("latitude").GetDouble(),
                    first.GetProperty("longitude").GetDouble(),
                    first.TryGetProperty("name", out var n) ? n.GetString() : null);
                _cache.Set(key, point, TimeSpan.FromDays(7));
                return point;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Konum geocode edilemedi: {Query}", query);
        }
        return null;
    }

    private static WeatherSnapshotDto FallbackWeather(Site? site)
    {
        var code = 2;
        var (condition, icon) = DescribeWeather(code);
        var culture = new CultureInfo("tr-TR");
        var days = Enumerable.Range(0, 5).Select(i =>
        {
            var date = DateTime.Today.AddDays(i);
            var dayCode = new[] { 2, 3, 61, 2, 0 }[i];
            var (c, ic) = DescribeWeather(dayCode);
            return new WeatherDayDto(date.ToString("yyyy-MM-dd"), i == 0 ? "Bugün" : date.ToString("ddd", culture),
                dayCode, c, ic, 12 + i % 3, 19 + i % 4);
        }).ToList();

        return new WeatherSnapshotDto(site?.City ?? "İstanbul", site?.District,
            site?.Latitude ?? 41.0082, site?.Longitude ?? 28.9784,
            17, 16, 64, 9, code, condition, icon, days, DateTime.Now, false);
    }

    private static (string Condition, string Icon) DescribeWeather(int code) => code switch
    {
        0 => ("Açık", "☀️"),
        1 => ("Az bulutlu", "🌤️"),
        2 => ("Parçalı bulutlu", "⛅"),
        3 => ("Kapalı", "☁️"),
        45 or 48 => ("Sisli", "🌫️"),
        51 or 53 or 55 => ("Çisenti", "🌦️"),
        56 or 57 => ("Dondurucu çisenti", "🌧️"),
        61 or 63 => ("Yağmurlu", "🌧️"),
        65 => ("Şiddetli yağmur", "🌧️"),
        66 or 67 => ("Dondurucu yağmur", "🌧️"),
        71 or 73 or 75 or 77 => ("Kar", "🌨️"),
        80 or 81 => ("Sağanak", "🌦️"),
        82 => ("Şiddetli sağanak", "🌧️"),
        85 or 86 => ("Kar sağanağı", "🌨️"),
        95 => ("Fırtına", "⛈️"),
        96 or 99 => ("Dolulu fırtına", "⛈️"),
        _ => ("Bilinmiyor", "🌡️"),
    };

    private sealed record GeoPoint(double Latitude, double Longitude, string? Name);

    // ---------------- HABERLER (RSS / Atom) ----------------
    private async Task<NewsSnapshotDto> GetNewsAsync(CancellationToken ct)
    {
        const string key = "integrations:news";
        if (_cache.TryGetValue(key, out NewsSnapshotDto? cached) && cached is not null) return cached;

        try
        {
            var feeds = _config.GetSection("Integrations:News:Feeds").Get<List<NewsFeed>>()
                        ?? new List<NewsFeed>
                        {
                            new() { Name = "NTV Ekonomi", Url = "https://www.ntv.com.tr/ekonomi.rss" },
                            new() { Name = "BBC Türkçe", Url = "https://feeds.bbci.co.uk/turkce/rss.xml" },
                            new() { Name = "NTV Türkiye", Url = "https://www.ntv.com.tr/turkiye.rss" },
                        };
            var maxItems = _config.GetValue<int?>("Integrations:News:MaxItems") ?? 8;

            var results = await Task.WhenAll(feeds.Select(feed => FetchFeedAsync(feed, ct)));
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var items = new List<NewsItemDto>();
            foreach (var item in results.SelectMany(x => x)
                         .OrderByDescending(x => x.PublishedAt ?? DateTime.MinValue))
            {
                if (string.IsNullOrWhiteSpace(item.Title) || !seen.Add(item.Title)) continue;
                items.Add(item);
                if (items.Count >= maxItems) break;
            }

            if (items.Count == 0) throw new InvalidOperationException("Hiçbir haber akışı okunamadı.");
            var snapshot = new NewsSnapshotDto(items, DateTime.Now, true);
            _cache.Set(key, snapshot, TimeSpan.FromMinutes(10));
            return snapshot;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Haber akışları alınamadı, örnek veri kullanılıyor.");
            var fallback = new NewsSnapshotDto(new List<NewsItemDto>
            {
                new("Canlı haber akışı şu anda alınamıyor. İnternet bağlantısını kontrol edip tekrar deneyin.",
                    "https://www.ntv.com.tr", "Sistem", DateTime.Now, "Haber servisi geçici olarak kullanılamıyor."),
            }, DateTime.Now, false);
            _cache.Set(key, fallback, TimeSpan.FromMinutes(2));
            return fallback;
        }
    }

    private async Task<List<NewsItemDto>> FetchFeedAsync(NewsFeed feed, CancellationToken ct)
    {
        try
        {
            var xml = await Client.GetStringAsync(feed.Url, ct);
            var doc = XDocument.Parse(xml);
            var root = doc.Root;
            if (root is null) return new List<NewsItemDto>();

            var rootName = root.Name.LocalName.ToLowerInvariant();
            var items = new List<NewsItemDto>();

            if (rootName == "rss")
            {
                var channel = root.Elements().FirstOrDefault(e => e.Name.LocalName == "channel");
                if (channel is null) return items;
                foreach (var item in channel.Elements().Where(e => e.Name.LocalName == "item"))
                {
                    items.Add(new NewsItemDto(
                        Clean(ElementValue(item, "title")),
                        ElementValue(item, "link")?.Trim() ?? "",
                        feed.Name,
                        ParseDate(ElementValue(item, "pubDate")),
                        Shorten(Clean(ElementValue(item, "description")))));
                }
            }
            else if (rootName == "feed")
            {
                foreach (var entry in root.Elements().Where(e => e.Name.LocalName == "entry"))
                {
                    var link = entry.Elements().FirstOrDefault(e => e.Name.LocalName == "link" && (string?)e.Attribute("rel") == "alternate")
                               ?? entry.Elements().FirstOrDefault(e => e.Name.LocalName == "link");
                    var href = link is null ? null : (string?)link.Attribute("href") ?? link.Value;
                    items.Add(new NewsItemDto(
                        Clean(ElementValue(entry, "title")),
                        href?.Trim() ?? "",
                        feed.Name,
                        ParseDate(ElementValue(entry, "published") ?? ElementValue(entry, "updated")),
                        Shorten(Clean(ElementValue(entry, "summary") ?? ElementValue(entry, "content")))));
                }
            }

            return items.Where(x => !string.IsNullOrWhiteSpace(x.Title) && !string.IsNullOrWhiteSpace(x.Link)).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Haber akışı okunamadı: {Feed}", feed.Name);
            return new List<NewsItemDto>();
        }
    }

    private static string? ElementValue(XElement parent, string localName)
        => parent.Elements().FirstOrDefault(e => e.Name.LocalName == localName)?.Value;

    private static DateTime? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var offset))
            return offset.LocalDateTime;
        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
    }

    private static string Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var decoded = WebUtility.HtmlDecode(value);
        var withoutTags = Regex.Replace(decoded, "<[^>]+>", " ");
        return Regex.Replace(withoutTags, "\\s+", " ").Trim();
    }

    private static string? Shorten(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Length > 180 ? value[..177] + "..." : value;

    private sealed class NewsFeed
    {
        public string Name { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
    }
}
