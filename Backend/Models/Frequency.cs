namespace Backend.Models
{
    public class Frequency
    {
        public string TripId { get; set; } = "";
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int HeadwaySecs { get; set; }
    }
}