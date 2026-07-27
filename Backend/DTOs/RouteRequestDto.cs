namespace Backend.DTOs
{   // RouteRequestDto represents the request data for a route calculation, including the starting and ending coordinates.
    public class RouteRequestDto
    {
        public double FromLatitude { get; set; }
        public double FromLongitude { get; set; }

        public double ToLatitude { get; set; }
        public double ToLongitude { get; set; }
    }
}
