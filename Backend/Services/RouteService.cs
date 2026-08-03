using Backend.DTOs;
using Backend.Interfaces;
using Backend.Models;

namespace Backend.Services;

public class RouteService : IRouteService
{
    private readonly GTFSService _gtfsService;

    public RouteService(GTFSService gtfsService)
    {
        _gtfsService = gtfsService;
    }

    public async Task<RouteResponseDto> GetRouteAsync(
        RouteRequestDto request)
    {
        // ---------------------------------------------------------
        // FIND GANGBARE STOPPESTEDER
        // ---------------------------------------------------------

        var fromStops = _gtfsService
            .GetWalkableStops(request.FromLatitude, request.FromLongitude, 800, 5)
            .Select(x => x.Stop)
            .ToList();

        var toStops = _gtfsService
            .GetWalkableStops(request.ToLatitude, request.ToLongitude, 800, 5)
            .Select(x => x.Stop)
            .ToList();

        Console.WriteLine("----- ROUTE SEARCH -----");
        Console.WriteLine($"From: {request.FromLatitude}, {request.FromLongitude}");
        Console.WriteLine($"To: {request.ToLatitude}, {request.ToLongitude}");

        Console.WriteLine("Nearest FROM stops:");
        foreach (var stop in fromStops)
            Console.WriteLine($"{stop.StopId} - {stop.Name}");

        Console.WriteLine("Nearest TO stops:");
        foreach (var stop in toStops)
            Console.WriteLine($"{stop.StopId} - {stop.Name}");

        // ---------------------------------------------------------
        // FIND REJSE (0, 1 eller 2 skift — via RAPTOR-lignende søgning)
        // ---------------------------------------------------------
        //
        // FindConnections erstatter de tidligere to separate spor
        // (direkte rute + ét-skift-søgning). Den finder allerede
        // direkte forbindelser i runde 0, så vi behøver ikke længere
        // en separat FindDirectRoute-metode.
        //
        // ---------------------------------------------------------

        var fromStopIds = fromStops.Select(x => x.StopId).ToList();
        var toStopIds = toStops.Select(x => x.StopId).ToList();

        var journeys = _gtfsService.FindConnections(
            fromStopIds,
            toStopIds,
            maxTransfers: 2);

        if (journeys.Count == 0)
        {
            Console.WriteLine("No journeys found.");
            return new RouteResponseDto();
        }

        var bestJourney = journeys.First();

        Console.WriteLine(
            $"JOURNEY FOUND: {bestJourney.Legs.Count} leg(s), " +
            $"{bestJourney.TransferCount} transfer(s), " +
            $"departure {bestJourney.DepartureTime}, arrival {bestJourney.ArrivalTime}");

        // ---------------------------------------------------------
        // BYG DTO'ER (legs + geometri)
        // ---------------------------------------------------------

        var legs = bestJourney.Legs
            .Select(BuildLegDto)
            .ToList();

        var combinedGeometry = legs
            .SelectMany(l => l.Geometry)
            .ToList();

        return new RouteResponseDto
        {
            Distance = CalculateGeometryDistance(combinedGeometry),
            Duration = (bestJourney.ArrivalTime - bestJourney.DepartureTime).TotalSeconds,
            Geometry = combinedGeometry,
            Legs = legs
        };
    }


    // =============================================================
    // BYG EN RouteLegDto UD FRA EN JourneyLeg
    // =============================================================

    private RouteLegDto BuildLegDto(JourneyLeg leg)
    {
        var fromStopName = _gtfsService.GetStopById(leg.FromStop.StopId)?.Name ?? leg.FromStop.StopId;
        var toStopName = _gtfsService.GetStopById(leg.ToStop.StopId)?.Name ?? leg.ToStop.StopId;

        return new RouteLegDto
        {
            Line = leg.Route.ShortName,
            Destination = leg.Trip.HeadSign,

            FromStop = fromStopName,
            ToStop = toStopName,

            DepartureTime = leg.FromStop.DepartureTime,
            ArrivalTime = leg.ToStop.ArrivalTime,

            DurationMinutes = Math.Max(
                0,
                (int)(leg.ToStop.ArrivalTime - leg.FromStop.DepartureTime).TotalMinutes),

            Geometry = BuildGeometryForTripSegment(
                leg.Trip.TripId,
                leg.FromStop.StopSequence,
                leg.ToStop.StopSequence)
        };
    }


    // =============================================================
    // GEOMETRI-HJÆLPERE
    // =============================================================

    // Summerer luftlinjeafstanden mellem hvert på-hinanden-følgende
    // koordinatpar i en geometri-liste. Bruges til at give et samlet
    // distance-tal, når geometrien allerede er bygget af stop-koordinater.
    private static double CalculateGeometryDistance(List<List<double>> geometry)
    {
        double total = 0;

        for (int i = 0; i < geometry.Count - 1; i++)
        {
            var (lon1, lat1) = (geometry[i][0], geometry[i][1]);
            var (lon2, lat2) = (geometry[i + 1][0], geometry[i + 1][1]);

            total += GTFSService.GetDistance(lat1, lon1, lat2, lon2);
        }

        return total;
    }

    // Bygger en liste af [longitude, latitude]-koordinater for stoppene
    // mellem (og inkl.) fromSequence og toSequence på en given trip.
    private List<List<double>> BuildGeometryForTripSegment(
        string tripId,
        int fromSequence,
        int toSequence)
    {
        var tripStops = _gtfsService.GetStopTimesForTrip(tripId);

        var pathStops = tripStops
            .Where(ts => ts.StopSequence >= fromSequence && ts.StopSequence <= toSequence)
            .OrderBy(ts => ts.StopSequence)
            .ToList();

        var geometry = new List<List<double>>();

        foreach (var stopTime in pathStops)
        {
            var stop = _gtfsService.GetStopById(stopTime.StopId);

            if (stop == null)
                continue;

            // [longitude, latitude] — samme konvention som OpenRouteService,
            // som MapView.tsx allerede forventer
            geometry.Add(new List<double> { stop.Longitude, stop.Latitude });
        }

        return geometry;
    }
}