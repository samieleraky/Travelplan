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
        var fromStops = _gtfsService
    .GetWalkableStops(request.FromLatitude, request.FromLongitude, 800, 10)
    .Select(x => x.Stop)
    .Concat(_gtfsService.GetNearbyHubStops(request.FromLatitude, request.FromLongitude, 1500))
    .Concat(_gtfsService.GetStructuralHubStops(request.FromLatitude, request.FromLongitude, 1500))
    .GroupBy(s => s.StopId)
    .Select(g => g.First())
    .ToList();

        var toStops = _gtfsService
            .GetWalkableStops(request.ToLatitude, request.ToLongitude, 800, 10)
            .Select(x => x.Stop)
            .Concat(_gtfsService.GetNearbyHubStops(request.ToLatitude, request.ToLongitude, 1500))
            .Concat(_gtfsService.GetStructuralHubStops(request.ToLatitude, request.ToLongitude, 1500))
            .GroupBy(s => s.StopId)
            .Select(g => g.First())
            .ToList();

        var fromStopIds = fromStops.Select(x => x.StopId).ToList();
        var toStopIds = toStops.Select(x => x.StopId).ToList();

        var journeys = _gtfsService.FindConnections(fromStopIds, toStopIds, maxTransfers: 2);

        if (journeys.Count == 0)
            return new RouteResponseDto();

        var options = new List<TripOptionDto>();

        foreach (var journey in journeys.Take(5))
        {
            var option = await BuildTripOptionAsync(journey, request);
            options.Add(option);
        }

        var deduped = options
            .GroupBy(o => string.Join("|", o.Legs.Where(l => l.Type == "bus").Select(l => $"{l.Line}@{l.ArrivalTime}")))
            .Select(g => g.First())
            .OrderBy(o => o.ArrivalTime)
            .ToList();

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

        var legs = new List<RouteLegDto>();

        // Gåben 1: fra brugerens startpunkt til første stop
        if (firstStopInfo != null)
        {
            var walkToStop = await BuildWalkLegAsync(
                request.FromLatitude, request.FromLongitude,
                firstStopInfo.Latitude, firstStopInfo.Longitude,
                "Din placering", firstStopInfo.Name);

            if (walkToStop != null)
                legs.Add(walkToStop);
        }

        legs.AddRange(busLegs);

        // Gåben 2: fra sidste stop til brugerens destination
        if (lastStopInfo != null)
        {
            var walkFromStop = await BuildWalkLegAsync(
                lastStopInfo.Latitude, lastStopInfo.Longitude,
                request.ToLatitude, request.ToLongitude,
                lastStopInfo.Name, "Destination");

            if (walkFromStop != null)
                legs.Add(walkFromStop);
        }

        var geometry = legs.SelectMany(l => l.Geometry).ToList();

        // Samlet varighed inkluderer nu gangtid i begge ender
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
            Geometry = BuildGeometryForTripSegment(leg.Trip.TripId, leg.FromStop.StopSequence, leg.ToStop.StopSequence)
        };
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
            // ORS utilgængelig eller fejl — spring gangbenet over frem for at fejle hele rejsen
            return null;
        }
    }

    // =============================================================
    // GEOMETRI-HJÆLPERE (uændrede)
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
            // Find koordinaterne for fra- og til-stoppet, og brug dem til
            // at klippe shape-kurven til det relevante udsnit.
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

        // Fallback: gammel stop-til-stop metode, hvis der ikke findes en shape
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

    // Den gamle metode, omdøbt og bevaret som fallback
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