namespace Backend.DTOs
{
    public class TripOptionDto
    {
        public TimeSpan DepartureTime { get; set; }
        public TimeSpan ArrivalTime { get; set; }
        public double DurationSeconds { get; set; }
        public int TransferCount { get; set; }
        public double Distance { get; set; }

        public List<List<double>> Geometry { get; set; } = new List<List<double>>();
        public List<RouteLegDto> Legs { get; set; } = new List<RouteLegDto>();
    }
}
