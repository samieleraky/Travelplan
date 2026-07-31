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

    // POST api/gtfs/nearby
    // Gets the nearest bus stops based on latitude and longitude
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

    // GET api/gtfs/{stopId}/departures
    // Gets the next departures from a specific bus stop
    [HttpGet("{stopId}/departures")]
    public IActionResult GetDepartures(
        string stopId,
        [FromQuery] int count = 5)
    {
        var departures =
            _gtfsService.GetNextDepartures(stopId, count);

        return Ok(departures);
    }

    [HttpGet("debug/{stopId}")]
    public IActionResult Debug(string stopId)
    {
        _gtfsService.DebugStopDepartures(stopId);

        return Ok();
    }

    // Calculates the distance between two points
    // using the Haversine formula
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

        var c =
            2 * Math.Atan2(
                Math.Sqrt(a),
                Math.Sqrt(1 - a));

        return R * c;
    }

    // Converts degrees to radians
    private static double DegreesToRadians(double degrees)
    {
        return degrees * Math.PI / 180;
    }
}