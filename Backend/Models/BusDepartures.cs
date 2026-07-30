namespace Backend.Models
{
    public class BusDepartures
    {
        public string RouteNumber { get; set; } = "";
        public string Destination { get; set; } = "";
        public TimeSpan Departure { get; set; }
    }
}
