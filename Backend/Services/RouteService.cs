using System.Text;
using System.Text.Json;
using Backend.DTOs;
using Backend.Interfaces;

namespace Backend.Services;

public class RouteService : IRouteService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public RouteService(
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task<RouteResponseDto> GetRouteAsync(
    RouteRequestDto request)
    {
        var apiKey = _configuration["OpenRouteService:ApiKey"];

        var body = new
        {
            coordinates = new[]
            {
            new[]
            {
                request.FromLongitude,
                request.FromLatitude
            },
            new[]
            {
                request.ToLongitude,
                request.ToLatitude
            }
        },

            // VIGTIGT:
            // Bed OpenRouteService om GeoJSON-geometri
            options = new
            {
                avoid_features = new string[] { }
            }
        };

        var json = JsonSerializer.Serialize(body);

        var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json"
        );

        _httpClient.DefaultRequestHeaders.Clear();

        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation(
            "Authorization",
            apiKey
        );

        // OpenRouteService GeoJSON endpoint
        // OBS: geometrien kommer IKKE som GeoJSON hvis man bruger
        // "?geometry_format=geojson" på det almindelige endpoint.
        // Man skal bruge det dedikerede "/geojson"-endpoint i stedet.
        var url =
            $"https://api.openrouteservice.org/v2/directions/{request.Profile}/geojson";

        var orsResponse = await _httpClient.PostAsync(
            url,
            content
        );

        var responseJson =
            await orsResponse.Content.ReadAsStringAsync();

        // Hvis OpenRouteService giver fejl, så vis den rigtige fejl
        if (!orsResponse.IsSuccessStatusCode)
        {
            throw new Exception(
                $"OpenRouteService error: {responseJson}"
            );
        }

        using var document =
            JsonDocument.Parse(responseJson);

        var root = document.RootElement;

        // GeoJSON-endpointet returnerer en FeatureCollection,
        // så ruten ligger i "features", ikke i "routes"
        var feature = root
            .GetProperty("features")[0];

        var properties = feature
            .GetProperty("properties");

        var summary = properties
            .GetProperty("summary");

        var distance =
            summary
                .GetProperty("distance")
                .GetDouble();

        var duration =
            summary
                .GetProperty("duration")
                .GetDouble();

        // GeoJSON geometry
        var geometry =
            feature.GetProperty("geometry");

        var coordinates =
            geometry.GetProperty("coordinates");

        var routeGeometry =
            new List<List<double>>();

        foreach (var coordinate in coordinates.EnumerateArray())
        {
            var longitude =
                coordinate[0].GetDouble();

            var latitude =
                coordinate[1].GetDouble();

            routeGeometry.Add(
                new List<double>
                {
                longitude,
                latitude
                }
            );
        }

        return new RouteResponseDto
        {
            Distance = distance,
            Duration = duration,
            Geometry = routeGeometry
        };
    }
}