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
        var now = DateTime.Now.TimeOfDay;

        // Find de 5 stoppesteder, der ligger tættest
        // på start og destination.
        var fromStops = GetNearestStops(
            request.FromLatitude,
            request.FromLongitude,
            5);

        var toStops = GetNearestStops(
            request.ToLatitude,
            request.ToLongitude,
            5);

        Console.WriteLine("----- ROUTE SEARCH -----");

        Console.WriteLine(
            $"From: {request.FromLatitude}, {request.FromLongitude}");

        Console.WriteLine(
            $"To: {request.ToLatitude}, {request.ToLongitude}");

        Console.WriteLine("Nearest FROM stops:");

        foreach (var stop in fromStops)
        {
            Console.WriteLine(
                $"{stop.StopId} - {stop.Name}");
        }

        Console.WriteLine("Nearest TO stops:");

        foreach (var stop in toStops)
        {
            Console.WriteLine(
                $"{stop.StopId} - {stop.Name}");
        }

        // Første version:
        // Forsøg at finde en direkte busforbindelse.
        foreach (var fromStop in fromStops)
        {
            foreach (var toStop in toStops)
            {
                var route = FindDirectRoute(
                    fromStop,
                    toStop,
                    now);

                if (route == null)
                    continue;

                Console.WriteLine(
                    $"DIRECT ROUTE FOUND: " +
                    $"{route.Line} " +
                    $"{route.FromStop} -> " +
                    $"{route.ToStop}");

                return new RouteResponseDto
                {
                    Duration = route.DurationMinutes * 60,

                    Legs = new List<RouteLegDto>
                    {
                        route
                    }
                };
            }
        }

        Console.WriteLine(
            "No direct route found.");

        return new RouteResponseDto();
    }


    // ---------------------------------------------------------
    // FIND NEAREST STOPS
    // ---------------------------------------------------------

    private List<BusStop> GetNearestStops(
        double latitude,
        double longitude,
        int count)
    {
        return _gtfsService.Stops
            .OrderBy(stop =>
                GetDistance(
                    latitude,
                    longitude,
                    stop.Latitude,
                    stop.Longitude))
            .Take(count)
            .ToList();
    }


    // ---------------------------------------------------------
    // FIND DIRECT BUS ROUTE
    // ---------------------------------------------------------

    private RouteLegDto? FindDirectRoute(
        BusStop fromStop,
        BusStop toStop,
        TimeSpan earliestDeparture)
    {
        // Find alle afgange fra start-stoppestedet
        // efter det aktuelle tidspunkt.
        var departures = _gtfsService.StopTimes
            .Where(st =>
                st.StopId == fromStop.StopId &&
                st.DepartureTime >= earliestDeparture)
            .OrderBy(st => st.DepartureTime)
            .ToList();

        foreach (var departure in departures)
        {
            // Find samme trip ved destinationen.
            //
            // StopSequence er vigtigt:
            // destinationen skal komme EFTER start-stoppet.
            var arrival = _gtfsService.StopTimes
                .Where(st =>
                    st.TripId == departure.TripId &&
                    st.StopId == toStop.StopId &&
                    st.StopSequence > departure.StopSequence)
                .OrderBy(st => st.StopSequence)
                .FirstOrDefault();

            if (arrival == null)
                continue;


            // Find trip
            var trip = _gtfsService.Trips
                .FirstOrDefault(t =>
                    t.TripId == departure.TripId);

            if (trip == null)
                continue;


            // Find route
            var route = _gtfsService.Routes
                .FirstOrDefault(r =>
                    r.RouteId == trip.RouteId);

            if (route == null)
                continue;


            var duration =
                arrival.ArrivalTime -
                departure.DepartureTime;


            return new RouteLegDto
            {
                Line = route.ShortName,

                Destination = trip.HeadSign,

                FromStop = fromStop.Name,

                ToStop = toStop.Name,

                DepartureTime =
                    departure.DepartureTime,

                ArrivalTime =
                    arrival.ArrivalTime,

                DurationMinutes =
                    (int)duration.TotalMinutes
            };
        }

        return null;
    }


    // ---------------------------------------------------------
    // HAVERSINE DISTANCE
    // ---------------------------------------------------------

    private static double GetDistance(
        double lat1,
        double lon1,
        double lat2,
        double lon2)
    {
        const double R = 6371000;

        var dLat =
            DegreesToRadians(lat2 - lat1);

        var dLon =
            DegreesToRadians(lon2 - lon1);

        var a =
            Math.Sin(dLat / 2) *
            Math.Sin(dLat / 2)
            +
            Math.Cos(
                DegreesToRadians(lat1))
            *
            Math.Cos(
                DegreesToRadians(lat2))
            *
            Math.Sin(dLon / 2)
            *
            Math.Sin(dLon / 2);

        var c =
            2 *
            Math.Atan2(
                Math.Sqrt(a),
                Math.Sqrt(1 - a));

        return R * c;
    }


    private static double DegreesToRadians(
        double degrees)
    {
        return degrees * Math.PI / 180;
    }
}