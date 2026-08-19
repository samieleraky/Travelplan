namespace Backend.DTOs
{
    public class RouteRequestDto
    {
        public double FromLatitude { get; set; }
        public double FromLongitude { get; set; }

        public double ToLatitude { get; set; }
        public double ToLongitude { get; set; }

        public DateTime? DepartureDateTime { get; set; } 

        public string? Profile { get; set; }


    }
}