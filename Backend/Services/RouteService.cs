using System.Text;
using System.Text.Json;
using Backend.DTOs;
using Backend.DTOs.OpenRouteService;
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


    public async Task<RouteResponseDto> GetRouteAsync(RouteRequestDto request)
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


        var orsResponse = await _httpClient.PostAsync(
            "https://api.openrouteservice.org/v2/directions/driving-car",
            content
        );


        orsResponse.EnsureSuccessStatusCode();


        var responseJson = await orsResponse.Content.ReadAsStringAsync();


        var orsResult =
            JsonSerializer.Deserialize<OrsResponseDto>(
                responseJson
            );


        var route = orsResult!.Routes.First();


        return new RouteResponseDto
        {
            Distance = route.Summary.Distance,
            Duration = route.Summary.Duration,
            Geometry = new List<List<double>>()
        };
    }
}