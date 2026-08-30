using System.Xml.Linq;
using Backend.Models;
using Microsoft.Extensions.Caching.Memory;

namespace Backend.Services;

// Henter realtids-ankomster fra TITSA's uofficielle endpoint (samme som deres
// egen app bruger internt — ikke en offentligt dokumenteret API). Alt her
// fejler blidt (returnerer null) hvis "Titsa:IdApp" ikke er sat, eller kaldet
// fejler af en anden grund — controlleren falder så tilbage til de statiske
// GTFS-baserede afgange.
public class TitsaLiveService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly IMemoryCache _cache;

    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(20);

    public TitsaLiveService(
        HttpClient httpClient,
        IConfiguration configuration,
        IMemoryCache cache)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _cache = cache;
    }

    public async Task<List<BusDeparture>?> GetLiveDeparturesAsync(string stopId, int count)
    {
        var idApp = _configuration["Titsa:IdApp"];

        if (string.IsNullOrWhiteSpace(idApp))
            return null;

        var cacheKey = $"titsa-arrivals-{stopId}";

        if (_cache.TryGetValue(cacheKey, out List<BusDeparture>? cached) && cached != null)
            return cached.Take(count).ToList();

        try
        {
            var url =
                $"https://apps.titsa.com/apps/apps_sae_llegadas_parada.asp?idApp={idApp}&idParada={stopId}";

            var xml = await _httpClient.GetStringAsync(url);
            var departures = ParseArrivals(xml);

            _cache.Set(cacheKey, departures, CacheDuration);

            return departures.Take(count).ToList();
        }
        catch
        {
            // Endpointet er uofficielt og kan fejle/ændre sig uden varsel —
            // controlleren falder tilbage til statiske afgange i så fald.
            return null;
        }
    }

    private static List<BusDeparture> ParseArrivals(string xml)
    {
        var doc = XDocument.Parse(xml);
        var now = DateTime.Now.TimeOfDay;

        return doc.Descendants("llegada")
            .Select(el =>
            {
                var minutosText = el.Element("minutosParaLlegar")?.Value;

                if (!int.TryParse(minutosText, out var minutter))
                    return null;

                // now + minutter kan rulle forbi midnat — TimeSpan pakker ikke
                // det ind i et normalt 0-24-timers ur af sig selv (viser fx
                // "1.00:08:37" i stedet for "00:08:37"), så vi wrapper manuelt.
                var departureTime = now + TimeSpan.FromMinutes(minutter);
                departureTime = TimeSpan.FromTicks(departureTime.Ticks % TimeSpan.TicksPerDay);

                return new BusDeparture
                {
                    Line = el.Element("linea")?.Value ?? "",
                    Destination = el.Element("destinoLinea")?.Value ?? "",
                    DepartureTime = departureTime,
                    MinutesUntilDeparture = minutter
                };
            })
            .Where(x => x != null)
            .Cast<BusDeparture>()
            .OrderBy(x => x.MinutesUntilDeparture)
            .ToList();
    }
}
