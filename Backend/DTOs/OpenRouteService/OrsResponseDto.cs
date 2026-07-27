using System.Text.Json.Serialization;

namespace Backend.DTOs.OpenRouteService;

public class OrsResponseDto
{
    [JsonPropertyName("routes")]
    public List<OrsRouteDto> Routes { get; set; } = [];
}