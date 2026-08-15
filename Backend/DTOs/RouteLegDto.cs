using Backend.DTOs;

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

    // Alle stop bussen kører forbi på dette ben (inkl. fra/til-stop),
    // brugt til at markere hvert stoppested langs ruten på kortet.
    public List<StopMarkerDto> IntermediateStops { get; set; } = new List<StopMarkerDto>();

    // GTFS route_type: 0 = tram/letbane, 3 = bus. Kun relevant for "bus"-type ben.
    public int RouteType { get; set; } = 3;
}