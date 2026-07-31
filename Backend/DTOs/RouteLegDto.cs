namespace Backend.DTOs
{
    public class RouteLegDto
    {
        public string Line { get; set; } = "";
        public string Destination { get; set; } = "";

        public string FromStop { get; set; } = "";
        public string ToStop { get; set; } = "";

        public TimeSpan DepartureTime { get; set; }
        public TimeSpan ArrivalTime { get; set; }

        public int DurationMinutes { get; set; }
    }
}