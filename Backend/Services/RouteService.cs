using System.Text;
using System.Text.Json;
using Backend.DTOs;
using Backend.Interfaces;
using Backend.Models;

namespace Backend.Services;

public class RouteService : IRouteService
{
    private readonly GTFSService _gtfsService;
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public RouteService(
        GTFSService gtfsService,
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _gtfsService = gtfsService;
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task<RouteResponseDto> GetRouteAsync(RouteRequestDto request)
    {
        //Hvis bruger vælger gåtur
        if (request.Profile == "foot-walking")
            return await BuildWalkOnlyRouteAsync(request);

        var fromStops = _gtfsService
            .GetWalkableStops(request.FromLatitude, request.FromLongitude, 800, 10)
            .Select(x => x.Stop)
            .Concat(_gtfsService.GetNearbyHubStops(request.FromLatitude, request.FromLongitude, 1500))
            .Concat(_gtfsService.GetStructuralHubStops(request.FromLatitude, request.FromLongitude, 1500))
            .Concat(_gtfsService.GetNearbyTramStops(request.FromLatitude, request.FromLongitude, 1000))
            .GroupBy(s => s.StopId)
            .Select(g => g.First())
            .ToList();

        var toStops = _gtfsService
            .GetWalkableStops(request.ToLatitude, request.ToLongitude, 800, 10)
            .Select(x => x.Stop)
            .Concat(_gtfsService.GetNearbyHubStops(request.ToLatitude, request.ToLongitude, 1500))
            .Concat(_gtfsService.GetStructuralHubStops(request.ToLatitude, request.ToLongitude, 1500))
            .Concat(_gtfsService.GetNearbyTramStops(request.ToLatitude, request.ToLongitude, 1000))
            .GroupBy(s => s.StopId)
            .Select(g => g.First())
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

        var fromStopIds = fromStops.Select(x => x.StopId).ToList();
        var toStopIds = toStops.Select(x => x.StopId).ToList();

        DateTime? departureTime = request.DepartureDateTime;

        var journeys = _gtfsService.FindConnections(
            fromStopIds,
            toStopIds,
            maxTransfers: 2,
            departureTime: departureTime);

        if (journeys.Count == 0)
            return new RouteResponseDto();

        // FindConnections registrerer én kandidat-rejse for HVERT stop langs
        // ruten der ligger i søgeradius om destinationen (samme gælder for
        // ombordstigning). Det giver mange "rejser" der reelt er den samme
        // tur, bare med forskelligt på-/afstigningsstop. Behold kun den
        // kandidat pr. unik trip-sekvens der ligger tættest (luftlinje) på de
        // faktiske fra/til-koordinater, så vi ikke viser samme tur 5 gange
        // (og undgår unødvendige OpenRouteService-kald for de dårlige stop).
        journeys = journeys
            .GroupBy(j => string.Join(">", j.Legs.Select(l => l.Trip.TripId)))
            .Select(group => group
                .Select(j =>
                {
                    var boardStop = _gtfsService.GetStopById(j.Legs.First().FromStop.StopId);
                    var alightStop = _gtfsService.GetStopById(j.Legs.Last().ToStop.StopId);

                    var walkEstimate =
                        (boardStop != null
                            ? GTFSService.GetDistance(request.FromLatitude, request.FromLongitude, boardStop.Latitude, boardStop.Longitude)
                            : double.MaxValue) +
                        (alightStop != null
                            ? GTFSService.GetDistance(request.ToLatitude, request.ToLongitude, alightStop.Latitude, alightStop.Longitude)
                            : double.MaxValue);

                    return (Journey: j, WalkEstimate: walkEstimate);
                })
                .OrderBy(x => x.WalkEstimate)
                .First().Journey)
            .OrderBy(j => j.ArrivalTime)
            .ThenBy(j => j.TransferCount)
            .ToList();

        // Byg alle rejsemuligheder PARALLELT, i stedet for én ad gangen
        var optionTasks = journeys.Take(5).Select(j => BuildTripOptionAsync(j, request));
        var options = (await Task.WhenAll(optionTasks)).ToList();

        var deduped = options
            .GroupBy(o => string.Join("|", o.Legs.Where(l => l.Type == "bus").Select(l => $"{l.Line}@{l.ArrivalTime}")))
            .Select(g => g.First())
            .OrderBy(o => o.ArrivalTime)
            .ToList();

        if (deduped.Count == 0)
            return new RouteResponseDto();

        var best = deduped.First();

        return new RouteResponseDto
        {
            Distance = best.Distance,
            Duration = best.DurationSeconds,
            Geometry = best.Geometry,
            Legs = best.Legs,
            Options = deduped
        };
    }


    //BuildWalkOnlyRouteAsync metode der udregner gåtur

    private async Task<RouteResponseDto> BuildWalkOnlyRouteAsync(RouteRequestDto request)
    {
        var walkLeg = await BuildWalkLegAsync(
            request.FromLatitude, request.FromLongitude,
            request.ToLatitude, request.ToLongitude,
            "Your location", "Destination");

        if (walkLeg == null)
            return new RouteResponseDto();

        var departure = (request.DepartureDateTime ?? DateTime.Now).TimeOfDay;
        var arrival = departure + TimeSpan.FromMinutes(walkLeg.DurationMinutes);

        walkLeg.DepartureTime = departure;
        walkLeg.ArrivalTime = arrival;

        var option = new TripOptionDto
        {
            DepartureTime = departure,
            ArrivalTime = arrival,
            DurationSeconds = walkLeg.DurationMinutes * 60,
            TransferCount = 0,
            Distance = walkLeg.WalkDistanceMeters ?? 0,
            Geometry = walkLeg.Geometry,
            Legs = new List<RouteLegDto> { walkLeg }
        };

        return new RouteResponseDto
        {
            Distance = option.Distance,
            Duration = option.DurationSeconds,
            Geometry = option.Geometry,
            Legs = option.Legs,
            Options = new List<TripOptionDto> { option }
        };
    }

    // =============================================================
    // BYG ÉN REJSEMULIGHED, MED GANGBEN FØR/EFTER BUSLEGENE
    // =============================================================

    private async Task<TripOptionDto> BuildTripOptionAsync(Journey journey, RouteRequestDto request)
    {
        var busLegs = journey.Legs.Select(BuildBusLegDto).ToList();

        var firstStop = journey.Legs.First().FromStop;
        var lastStop = journey.Legs.Last().ToStop;

        var firstStopInfo = _gtfsService.GetStopById(firstStop.StopId);
        var lastStopInfo = _gtfsService.GetStopById(lastStop.StopId);

        // Start begge gåben-kald PARALLELT, i stedet for at vente på det ene før det andet starter
        var walkToStopTask = firstStopInfo != null
            ? BuildWalkLegAsync(
                request.FromLatitude, request.FromLongitude,
                firstStopInfo.Latitude, firstStopInfo.Longitude,
                "Your location", firstStopInfo.Name)
            : Task.FromResult<RouteLegDto?>(null);

        var walkFromStopTask = lastStopInfo != null
            ? BuildWalkLegAsync(
                lastStopInfo.Latitude, lastStopInfo.Longitude,
                request.ToLatitude, request.ToLongitude,
                lastStopInfo.Name, "Destination")
            : Task.FromResult<RouteLegDto?>(null);

        // Vent på BEGGE samtidig, i stedet for den ene efter den anden
        await Task.WhenAll(walkToStopTask, walkFromStopTask);

        var legs = new List<RouteLegDto>();

        // Gåben har ingen egne klokkeslæt fra OpenRouteService (kun varighed),
        // så vi udleder dem her ift. det tilstødende transit-ben. Ellers falder
        // BuildTripOptionAsync tilbage til journey.DepartureTime/ArrivalTime
        // nedenfor og springer gangtiden helt over i den samlede rejsetid.
        if (walkToStopTask.Result != null)
        {
            var walkToStop = walkToStopTask.Result;
            var transitDeparture = busLegs.First().DepartureTime ?? journey.DepartureTime;
            walkToStop.ArrivalTime = transitDeparture;
            walkToStop.DepartureTime = transitDeparture - TimeSpan.FromMinutes(walkToStop.DurationMinutes);
            legs.Add(walkToStop);
        }

        legs.AddRange(busLegs);

        if (walkFromStopTask.Result != null)
        {
            var walkFromStop = walkFromStopTask.Result;
            var transitArrival = busLegs.Last().ArrivalTime ?? journey.ArrivalTime;
            walkFromStop.DepartureTime = transitArrival;
            walkFromStop.ArrivalTime = transitArrival + TimeSpan.FromMinutes(walkFromStop.DurationMinutes);
            legs.Add(walkFromStop);
        }

        var geometry = legs.SelectMany(l => l.Geometry).ToList();

        var departure = legs.First().DepartureTime ?? journey.DepartureTime;
        var arrival = legs.Last().ArrivalTime ?? journey.ArrivalTime;

        return new TripOptionDto
        {
            DepartureTime = departure,
            ArrivalTime = arrival,
            DurationSeconds = (arrival - departure).TotalSeconds,
            TransferCount = journey.TransferCount,
            Distance = CalculateGeometryDistance(geometry),
            Geometry = geometry,
            Legs = legs
        };
    }

    private RouteLegDto BuildBusLegDto(JourneyLeg leg)
    {
        var fromStopName = _gtfsService.GetStopById(leg.FromStop.StopId)?.Name ?? leg.FromStop.StopId;
        var toStopName = _gtfsService.GetStopById(leg.ToStop.StopId)?.Name ?? leg.ToStop.StopId;

        return new RouteLegDto
        {
            Type = "bus",
            Line = leg.Route.ShortName,
            Destination = leg.Trip.HeadSign,
            FromStop = fromStopName,
            ToStop = toStopName,
            DepartureTime = leg.FromStop.DepartureTime,
            ArrivalTime = leg.ToStop.ArrivalTime,
            DurationMinutes = Math.Max(0, (int)(leg.ToStop.ArrivalTime - leg.FromStop.DepartureTime).TotalMinutes),
            Geometry = BuildGeometryForTripSegment(leg.Trip.TripId, leg.FromStop.StopSequence, leg.ToStop.StopSequence),
            IntermediateStops = BuildIntermediateStops(leg.Trip.TripId, leg.FromStop.StopSequence, leg.ToStop.StopSequence),
            RouteType = leg.Route.RouteType // ny
        };
    }

    // Henter alle stop bussen rammer mellem (og inkl.) fromSequence og toSequence,
    // til brug for stop-markører på kortet.
    private List<StopMarkerDto> BuildIntermediateStops(string tripId, int fromSequence, int toSequence)
    {
        var tripStops = _gtfsService.GetStopTimesForTrip(tripId);

        return tripStops
            .Where(ts => ts.StopSequence >= fromSequence && ts.StopSequence <= toSequence)
            .OrderBy(ts => ts.StopSequence)
            .Select(ts => _gtfsService.GetStopById(ts.StopId))
            .Where(s => s != null)
            .Select(s => new StopMarkerDto
            {
                StopId = s!.StopId,
                Name = s.Name,
                Latitude = s.Latitude,
                Longitude = s.Longitude
            })
            .ToList();
    }




    // =============================================================
    // GANGBEN VIA OPENROUTESERVICE
    // =============================================================

    private async Task<RouteLegDto?> BuildWalkLegAsync(
        double fromLat, double fromLon,
        double toLat, double toLon,
        string fromName, string toName)
    {
        var apiKey = _configuration["OpenRouteService:ApiKey"];

        if (string.IsNullOrWhiteSpace(apiKey))
            return null;

        var body = new
        {
            coordinates = new[]
            {
                new[] { fromLon, fromLat },
                new[] { toLon, toLat }
            }
        };

        var json = JsonSerializer.Serialize(body);

        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "https://api.openrouteservice.org/v2/directions/foot-walking/geojson");

        httpRequest.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
        httpRequest.Content = content;

        try
        {
            var response = await _httpClient.SendAsync(httpRequest);

            if (!response.IsSuccessStatusCode)
                return null;

            var responseJson = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(responseJson);

            var feature = document.RootElement.GetProperty("features")[0];
            var properties = feature.GetProperty("properties");
            var summary = properties.GetProperty("summary");

            var distance = summary.GetProperty("distance").GetDouble();
            var duration = summary.GetProperty("duration").GetDouble();

            var geometry = new List<List<double>>();
            foreach (var coord in feature.GetProperty("geometry").GetProperty("coordinates").EnumerateArray())
            {
                geometry.Add(new List<double> { coord[0].GetDouble(), coord[1].GetDouble() });
            }

            return new RouteLegDto
            {
                Type = "walk",
                FromStop = fromName,
                ToStop = toName,
                DurationMinutes = Math.Max(1, (int)(duration / 60)),
                WalkDistanceMeters = distance,
                Geometry = geometry
            };
        }
        catch
        {
            return null;
        }
    }

    // =============================================================
    // GEOMETRI-HJÆLPERE
    // =============================================================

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

    private List<List<double>> BuildGeometryForTripSegment(
        string tripId,
        int fromSequence,
        int toSequence)
    {
        var trip = _gtfsService.GetTripById(tripId);

        if (trip != null &&
            !string.IsNullOrWhiteSpace(trip.ShapeId) &&
            _gtfsService.Shapes.TryGetValue(trip.ShapeId, out var shapePoints) &&
            shapePoints.Count > 1)
        {
            var tripStops = _gtfsService.GetStopTimesForTrip(tripId);

            var fromStop = tripStops.FirstOrDefault(ts => ts.StopSequence == fromSequence);
            var toStop = tripStops.FirstOrDefault(ts => ts.StopSequence == toSequence);

            if (fromStop != null && toStop != null)
            {
                var fromCoord = _gtfsService.GetStopById(fromStop.StopId);
                var toCoord = _gtfsService.GetStopById(toStop.StopId);

                if (fromCoord != null && toCoord != null)
                {
                    var fromIndex = FindClosestShapeIndex(shapePoints, fromCoord.Latitude, fromCoord.Longitude);
                    var toIndex = FindClosestShapeIndex(shapePoints, toCoord.Latitude, toCoord.Longitude);

                    var (startIdx, endIdx) = fromIndex <= toIndex ? (fromIndex, toIndex) : (toIndex, fromIndex);

                    return shapePoints
                        .Skip(startIdx)
                        .Take(endIdx - startIdx + 1)
                        .Select(p => new List<double> { p.Lon, p.Lat })
                        .ToList();
                }
            }
        }

        return BuildGeometryFromStopsOnly(tripId, fromSequence, toSequence);
    }

    private static int FindClosestShapeIndex(List<(double Lat, double Lon)> shapePoints, double lat, double lon)
    {
        int bestIndex = 0;
        double bestDistance = double.MaxValue;

        for (int i = 0; i < shapePoints.Count; i++)
        {
            var distance = GTFSService.GetDistance(lat, lon, shapePoints[i].Lat, shapePoints[i].Lon);

            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    private List<List<double>> BuildGeometryFromStopsOnly(string tripId, int fromSequence, int toSequence)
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
            if (stop == null) continue;
            geometry.Add(new List<double> { stop.Longitude, stop.Latitude });
        }
        return geometry;
    }
}