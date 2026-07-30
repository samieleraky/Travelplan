using Backend.Models;

namespace Backend.Services;

public class TransitPlanner
{
    private readonly GTFSService _gtfs;

    public TransitPlanner(GTFSService gtfs)
    {
        _gtfs = gtfs;
    }

    public BusStop? FindNearestStop(double latitude, double longitude)
    {
        return _gtfs.Stops
            .OrderBy(s =>
                Math.Pow(s.Latitude - latitude, 2) +
                Math.Pow(s.Longitude - longitude, 2))
            .FirstOrDefault();
    }
}