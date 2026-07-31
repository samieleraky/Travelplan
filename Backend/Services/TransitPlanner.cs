using Backend.Models;

namespace Backend.Services
{
    public class TransitPlanner
    {
        private readonly GTFSService _gtfsService;

        public TransitPlanner(GTFSService gtfsService)
        {
            _gtfsService = gtfsService;
        }

        public BusStop? FindNearestStop(double latitude, double longitude)
        {
            return _gtfsService.Stops
                .OrderBy(stop =>
                    GetDistance(
                        latitude,
                        longitude,
                        stop.Latitude,
                        stop.Longitude))
                .FirstOrDefault();
        }

        private static double GetDistance(
            double lat1,
            double lon1,
            double lat2,
            double lon2)
        {
            const double earthRadius = 6371000;

            var dLat = DegreesToRadians(lat2 - lat1);
            var dLon = DegreesToRadians(lon2 - lon1);

            var a =
                Math.Sin(dLat / 2) *
                Math.Sin(dLat / 2) +
                Math.Cos(DegreesToRadians(lat1)) *
                Math.Cos(DegreesToRadians(lat2)) *
                Math.Sin(dLon / 2) *
                Math.Sin(dLon / 2);

            var c =
                2 * Math.Atan2(
                    Math.Sqrt(a),
                    Math.Sqrt(1 - a));

            return earthRadius * c;
        }

        private static double DegreesToRadians(double degrees)
        {
            return degrees * Math.PI / 180;
        }
    }
}