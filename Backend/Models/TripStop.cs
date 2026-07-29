namespace Backend.Models
{
    public class TripStop
    {
        public string TripId { get; set; } = "";
        public string StopId { get; set; } = "";
        public TimeSpan ArrivalTime { get; set; }

        public TimeSpan DepartureTime { get; set; }

        public int StopSequence { get; set; }
    }
}
