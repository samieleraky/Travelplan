namespace Backend.Models
{
    public class BusRoute
    {
        public string RouteId { get; set; } = "";
        public string ShortName { get; set; } = "";
        public string LongName { get; set; } = "";

        // GTFS route_type: 0 = tram, 3 = bus
        public int RouteType { get; set; } = 3;
    }
}
