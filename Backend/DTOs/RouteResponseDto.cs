namespace Backend.DTOs
{   // RouteResponseDto represents the response data for a route calculation, including distance, duration, and geometry.
    public class RouteResponseDto
    {
        public double Distance { get; set; }
        public double Duration { get; set; }
        public List<List<double>> Geometry { get; set; } = [];

        public List<RouteLegDto> Legs { get; set; } = [];

        // Nyt: alle fundne rejsemuligheder
        public List<TripOptionDto> Options { get; set; } = new List<TripOptionDto>();
    }
}
