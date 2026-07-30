namespace Backend.DTOs
{
    public class NearbyStopDto
    {
        public string StopId { get; set; } = "";
        public string Name { get; set; } = "";
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double Distance { get; set; } // Distance from the requested location in meters
    }
}
