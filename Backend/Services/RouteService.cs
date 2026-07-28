using System.Text;
using System.Text.Json;
using Backend.DTOs;
using Backend.Interfaces;

namespace Backend.Services;

public class RouteService : IRouteService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public RouteService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task<RouteResponseDto> GetRouteAsync(RouteRequestDto request)
    {
        var apiKey = _configuration["OpenRouteService:ApiKey"];

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new Exception("OpenRouteService API key is missing.");
        }

        var body = new
        {
            coordinates = new[]
            {
                new[] { request.FromLongitude, request.FromLatitude },
                new[] { request.ToLongitude, request.ToLatitude }
            }
        };

        var json = JsonSerializer.Serialize(body);

        var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json"
        );

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "https://api.openrouteservice.org/v2/directions/driving-car/geojson"
        );

        httpRequest.Headers.TryAddWithoutValidation(
            "Authorization",
            apiKey
        );

        httpRequest.Content = content;

        var orsResponse = await _httpClient.SendAsync(httpRequest);

        var responseJson = await orsResponse.Content.ReadAsStringAsync();

        if (!orsResponse.IsSuccessStatusCode)
        {
            throw new Exception(
                $"OpenRouteService returned {orsResponse.StatusCode}: {responseJson}"
            );
        }

        using var document = JsonDocument.Parse(responseJson);

        var route = document
            .RootElement
            .GetProperty("features")[0];

        var properties = route
            .GetProperty("properties");

        var summary = properties
            .GetProperty("summary");

        var distance = summary
            .GetProperty("distance")
            .GetDouble();

        var duration = summary
            .GetProperty("duration")
            .GetDouble();

        var geometry = route
            .GetProperty("geometry");

        var coordinates = geometry
            .GetProperty("coordinates");

        var routeCoordinates = new List<List<double>>();

        foreach (var coordinate in coordinates.EnumerateArray())
        {
            var longitude = coordinate[0].GetDouble();
            var latitude = coordinate[1].GetDouble();

            routeCoordinates.Add(new List<double>
            {
                longitude,
                latitude
            });
        }

        return new RouteResponseDto
        {
            Distance = distance,
            Duration = duration,
            Geometry = routeCoordinates
        };
    }
}