using System.Text.Json.Serialization;

namespace Backend.DTOs.OpenRouteService;

public class OrsRouteDto
{
    [JsonPropertyName("summary")]
    public OrsSummaryDto Summary { get; set; } = new();

    [JsonPropertyName("geometry")]
    public string Geometry { get; set; } = "";
}