// Models/TransferConnection.cs
namespace Backend.Models
{
    public class TransferConnection
    {
        public required BusRoute FirstRoute { get; set; }
        public required BusTrip FirstTrip { get; set; }
        public required TripStop FirstFromStop { get; set; }
        public required TripStop TransferFromStop { get; set; }

        public required BusRoute SecondRoute { get; set; }
        public required BusTrip SecondTrip { get; set; }
        public required TripStop TransferToStop { get; set; }
        public required TripStop FinalToStop { get; set; }
    }
}