using Backend.DTOs;
using Backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GTFSController : ControllerBase
{
    private readonly GTFSService _gtfsService;

    public GTFSController(GTFSService gtfsService)
    {
        _gtfsService = gtfsService;
    }

    // POST api/gtfs/nearby to get nearby stops based on latitude, longitude, and count
    [HttpPost("nearby")]
    public IActionResult GetNearbyStops(NearbyStopsRequest request)
    {
        var stops = _gtfsService.Stops
            .Select(stop => new NearbyStopDto
            {
                StopId = stop.StopId,
                Name = stop.Name,
                Latitude = stop.Latitude,
                Longitude = stop.Longitude,
                Distance = GetDistance(
                    request.Latitude,
                    request.Longitude,
                    stop.Latitude,
                    stop.Longitude)
            })
            .OrderBy(x => x.Distance)
            .Take(request.Count)
            .ToList();

        return Ok(stops);
    }
    //formular which calculates the distance between two points on the Earth using the Haversine formula
    private static double GetDistance(
        double lat1,
        double lon1,
        double lat2,
        double lon2)
    {
        const double R = 6371000;

        var dLat = DegreesToRadians(lat2 - lat1);
        var dLon = DegreesToRadians(lon2 - lon1);

        var a =
            Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
            Math.Cos(DegreesToRadians(lat1)) *
            Math.Cos(DegreesToRadians(lat2)) *
            Math.Sin(dLon / 2) *
            Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return R * c;
    }
    //helper method to convert degrees to radians
    private static double DegreesToRadians(double degrees)
    {
        return degrees * Math.PI / 180;
    }
}