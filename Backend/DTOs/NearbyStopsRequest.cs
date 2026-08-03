namespace Backend.DTOs
{
    public class NearbyStopsRequest
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public int Count { get; set; } = 5; // Default to 5 stops if not specified

        // Maks søgeradius i meter. 0 eller udeladt = brug controllerens standard (1000m)
        public double MaxRadiusMeters { get; set; } = 0;
    }
}
