namespace Backend.Models
{
    public class BusDeparture
    {
        public string Line { get; set; } = "";
        public string Destination { get; set; } = "";
        public TimeSpan DepartureTime { get; set; }

        public int MinutesUntilDeparture {  get; set; }
    }
}
