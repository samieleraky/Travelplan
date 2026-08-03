public class RouteLegDto
{
    // "walk" eller "bus"
    public string Type { get; set; } = "bus";

    // Kun relevant for "bus"
    public string? Line { get; set; }
    public string? Destination { get; set; }

    public string FromStop { get; set; } = "";
    public string ToStop { get; set; } = "";

    public TimeSpan? DepartureTime { get; set; }
    public TimeSpan? ArrivalTime { get; set; }

    public int DurationMinutes { get; set; }

    // Kun relevant for "walk"
    public double? WalkDistanceMeters { get; set; }

    public List<List<double>> Geometry { get; set; } = new List<List<double>>();
}