using System.Text.Json.Serialization;

namespace Backend.DTOs.OpenRouteService;

public class OrsSummaryDto
{
    [JsonPropertyName("distance")]
    public double Distance { get; set; }

    [JsonPropertyName("duration")]
    public double Duration { get; set; }
}