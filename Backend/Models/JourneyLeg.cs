namespace Backend.Models
{
    public class JourneyLeg
    {
        public required BusRoute Route { get; set; }
        public required BusTrip Trip { get; set; }
        public required TripStop FromStop { get; set; }
        public required TripStop ToStop { get; set; }
    }
}
