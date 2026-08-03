namespace Backend.Models
{
    public class Journey
    {
        public List<JourneyLeg> Legs { get; set; } = new List<JourneyLeg>();
        public TimeSpan DepartureTime => Legs.First().FromStop.DepartureTime;
        public TimeSpan ArrivalTime => Legs.Last().ToStop.ArrivalTime;
        public int TransferCount => Legs.Count - 1;
    }
}
