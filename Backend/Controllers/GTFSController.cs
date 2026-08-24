using Backend.DTOs;
using Backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GTFSController : ControllerBase
{
    private readonly GTFSService _gtfsService;
    private readonly TitsaLiveService _titsaLiveService;

    // Standard søgeradius i meter, hvis intet andet angives
    private const double DefaultRadiusMeters = 1000;

    public GTFSController(GTFSService gtfsService, TitsaLiveService titsaLiveService)
    {
        _gtfsService = gtfsService;
        _titsaLiveService = titsaLiveService;
    }

    // POST api/gtfs/nearby
    // Gets the nearest bus stops based on latitude and longitude, inden for en radius
    [HttpPost("nearby")]
    public IActionResult GetNearbyStops(NearbyStopsRequest request)
    {
        var radius = request.MaxRadiusMeters > 0
            ? request.MaxRadiusMeters
            : DefaultRadiusMeters;

        var stops = _gtfsService
            .GetNearbyStops(request.Latitude, request.Longitude, request.Count, radius)
            .Select(stop => new NearbyStopDto
            {
                StopId = stop.StopId,
                Name = stop.Name,
                Latitude = stop.Latitude,
                Longitude = stop.Longitude,
                Distance = GTFSService.GetDistance(
                    request.Latitude,
                    request.Longitude,
                    stop.Latitude,
                    stop.Longitude)
            })
            .ToList();

        return Ok(stops);
    }

    // GET api/gtfs/{stopId}/departures
    // Gets the next departures from a specific bus stop.
    // Forsøger live ankomster fra TITSA først; falder tilbage til de
    // statiske GTFS-baserede afgange hvis live-data ikke er tilgængelig.
    [HttpGet("{stopId}/departures")]
    public async Task<IActionResult> GetDepartures(
        string stopId,
        [FromQuery] int count = 5)
    {
        var liveDepartures =
            await _titsaLiveService.GetLiveDeparturesAsync(stopId, count);

        var departures =
            liveDepartures ?? _gtfsService.GetNextDepartures(stopId, count);

        return Ok(departures);
    }

    [HttpGet("debug/{stopId}")]
    public IActionResult Debug(string stopId)
    {
        _gtfsService.DebugStopDepartures(stopId);

        return Ok();
    }

    [HttpPost("debug/transfer-route")]
    public IActionResult DebugTransferRoute(
        [FromBody] RouteRequestDto request)
    {
        var radius = DefaultRadiusMeters;

        var fromStopIds = _gtfsService
            .GetNearbyStops(request.FromLatitude, request.FromLongitude, 5, radius)
            .Select(x => x.StopId)
            .ToList();

        var toStopIds = _gtfsService
            .GetNearbyStops(request.ToLatitude, request.ToLongitude, 5, radius)
            .Select(x => x.StopId)
            .ToList();

        Console.WriteLine("STARTING FindOneTransferConnections...");

        var routes = _gtfsService.FindOneTransferConnections(
            fromStopIds,
            toStopIds);

        Console.WriteLine(
            $"FindOneTransferConnections finished. Found: {routes.Count}");

        var result = routes
            .Take(10)
            .Select(x => new
            {
                FirstBus = new
                {
                    Line = x.FirstRoute.ShortName,
                    Destination = x.FirstTrip.HeadSign,
                    FromStop = x.FirstFromStop.StopId,
                    FromStopTime = x.FirstFromStop.DepartureTime,
                    TransferStop = x.TransferFromStop.StopId,
                    ArrivalAtTransfer = x.TransferFromStop.ArrivalTime
                },

                SecondBus = new
                {
                    Line = x.SecondRoute.ShortName,
                    Destination = x.SecondTrip.HeadSign,
                    TransferStop = x.TransferToStop.StopId,
                    DepartureFromTransfer = x.TransferToStop.DepartureTime,
                    ToStop = x.FinalToStop.StopId,
                    ArrivalAtDestination = x.FinalToStop.ArrivalTime
                }
            })
            .ToList();

        return Ok(result);
    }
}