using System.Globalization;
using System.Text;
using Backend.Models;

namespace Backend.Services
{
    public class GTFSService
    {
        // =========================================================
        // DATA
        // =========================================================

        public List<BusStop> Stops { get; } = new List<BusStop>();
        public List<TripStop> StopTimes { get; } = new List<TripStop>();
        public List<BusRoute> Routes { get; } = new List<BusRoute>();
        public List<BusTrip> Trips { get; } = new List<BusTrip>();
        public List<BusCalendar> Calendars { get; } = new List<BusCalendar>();
        public List<BusCalendarException> CalendarExceptions { get; } = new List<BusCalendarException>();


        // =========================================================
        // FAST LOOKUPS
        // =========================================================

        private readonly Dictionary<string, BusTrip> _tripsById =
            new Dictionary<string, BusTrip>();

        private readonly Dictionary<string, BusRoute> _routesById =
            new Dictionary<string, BusRoute>();

        private readonly Dictionary<string, BusStop> _stopsById =
            new Dictionary<string, BusStop>();

        private readonly Dictionary<string, List<TripStop>> _stopTimesByTrip =
            new Dictionary<string, List<TripStop>>();

        private readonly Dictionary<string, List<TripStop>> _stopTimesByStop =
            new Dictionary<string, List<TripStop>>();

        private readonly Dictionary<string, int> _routeCountByTerminalStop =
    new Dictionary<string, int>();

        public Dictionary<string, List<(double Lat, double Lon)>> Shapes { get; } =
    new Dictionary<string, List<(double Lat, double Lon)>>();

        private class SearchLimits
        {
            public int FirstDepartures;
            public int TransferStops;
            public int SecondDepartures;
        }


        // =========================================================
        // CONSTRUCTOR
        // =========================================================

        public GTFSService()
        {
            LoadStops();
            LoadRoutes();
            LoadTrips();
            LoadStopTimes();
            LoadCalendar();
            LoadCalendarDates();

            foreach (var trip in Trips)
                _tripsById[trip.TripId] = trip;

            foreach (var route in Routes)
                _routesById[route.RouteId] = route;

            foreach (var stop in Stops)
                _stopsById[stop.StopId] = stop;

            foreach (var group in StopTimes.GroupBy(x => x.TripId))
                _stopTimesByTrip[group.Key] = group.OrderBy(x => x.StopSequence).ToList();

            foreach (var group in StopTimes.GroupBy(x => x.StopId))
                _stopTimesByStop[group.Key] = group.OrderBy(x => x.DepartureTime).ToList();

            Console.WriteLine(
                $"GTFS loaded: {Stops.Count} stops, {Routes.Count} routes, " +
                $"{Trips.Count} trips, {StopTimes.Count} stop times.");

            BuildHubIndex();

            RunStartupDiagnostics();
        }

        

        // =========================================================
        // STRUKTUREL HUB-DETEKTION
        // =========================================================
        //
        // I stedet for at kende navnemønstre på forhånd (INTERCAMBIADOR,
        // AEROPUERTO, EMP. ...), finder vi knudepunkter STRUKTURELT: et stop,
        // der er endestation for mange forskellige linjer, er strukturelt
        // et vigtigt knudepunkt — uanset hvad det hedder. Det gør kandidat-
        // udvælgelsen robust overfor navnekonventioner, vi endnu ikke kender.
        //
        // =========================================================

        private void BuildHubIndex()
        {
            var routesPerStop = new Dictionary<string, HashSet<string>>();

            foreach (var trip in Trips)
            {
                if (!_stopTimesByTrip.TryGetValue(trip.TripId, out var stops) || stops.Count == 0)
                    continue;

                var terminalStopId = stops.Last().StopId;

                if (!routesPerStop.TryGetValue(terminalStopId, out var routeSet))
                {
                    routeSet = new HashSet<string>();
                    routesPerStop[terminalStopId] = routeSet;
                }

                routeSet.Add(trip.RouteId);
            }

            foreach (var (stopId, routeSet) in routesPerStop)
                _routeCountByTerminalStop[stopId] = routeSet.Count;

            var hubCount = _routeCountByTerminalStop.Count(kv => kv.Value >= 3);
            Console.WriteLine($"Hub index built: {_routeCountByTerminalStop.Count} terminal stops, {hubCount} qualify as hubs (>=3 routes).");
        }
        // =========================================================
        // STARTUP DIAGNOSTICS
        // =========================================================
        //
        // Kører automatisk hver gang appen starter, så vi ALTID kan se
        // om service_id'erne hænger sammen, og hvilket datointerval
        // calendar_dates.txt reelt dækker — uden at skulle tilføje
        // manuelle debug-linjer hver gang noget virker underligt.
        //
        // =========================================================

        private void RunStartupDiagnostics()
        {
            var tripServiceIds = new HashSet<string>(Trips.Select(t => t.ServiceId));
            var calendarServiceIds = new HashSet<string>(Calendars.Select(c => c.ServiceId));
            var calendarDateServiceIds = new HashSet<string>(CalendarExceptions.Select(c => c.ServiceId));

            var overlapWithCalendar = tripServiceIds.Intersect(calendarServiceIds).Count();
            var overlapWithCalendarDates = tripServiceIds.Intersect(calendarDateServiceIds).Count();

            Console.WriteLine("--- GTFS DIAGNOSTICS ---");
            Console.WriteLine($"Unique service_id in trips.txt: {tripServiceIds.Count}");
            Console.WriteLine($"Unique service_id in calendar.txt: {calendarServiceIds.Count} (overlap with trips: {overlapWithCalendar})");
            Console.WriteLine($"Unique service_id in calendar_dates.txt: {calendarDateServiceIds.Count} (overlap with trips: {overlapWithCalendarDates})");

            if (overlapWithCalendar == 0 && overlapWithCalendarDates == 0)
            {
                Console.WriteLine("WARNING: Ingen service_id fra trips.txt matcher calendar.txt eller calendar_dates.txt. " +
                    "Ingen busser vil nogensinde blive vist som 'kører i dag'. Tjek om GTFS-filerne stammer fra samme eksport.");
            }

            if (CalendarExceptions.Count > 0)
            {
                var minDate = CalendarExceptions.Min(c => c.Date);
                var maxDate = CalendarExceptions.Max(c => c.Date);

                Console.WriteLine($"calendar_dates.txt dækker datoer fra {minDate:yyyy-MM-dd} til {maxDate:yyyy-MM-dd}");

                var today = DateTime.Now.Date;

                if (today < minDate || today > maxDate)
                {
                    Console.WriteLine(
                        $"WARNING: Dags dato ({today:yyyy-MM-dd}) ligger UDENFOR det datointerval, " +
                        $"calendar_dates.txt dækker. Aktive services for i dag vil sandsynligvis være 0.");
                }
            }

            var activeToday = GetActiveServiceIds(DateTime.Now.Date);
            Console.WriteLine($"Active services for i dag ({DateTime.Now.Date:yyyy-MM-dd}): {activeToday.Count}");

            if (activeToday.Count == 0)
            {
                var fallback = FindNearestDateWithActiveServices(DateTime.Now.Date);

                if (fallback != null)
                {
                    Console.WriteLine(
                        $"Nærmeste dato med aktive services: {fallback:yyyy-MM-dd} " +
                        $"({GetActiveServiceIds(fallback.Value).Count} services)");
                }
                else
                {
                    Console.WriteLine("Ingen dato indenfor ±14 dage har nogen aktive services.");
                }
            }

            Console.WriteLine("--- END DIAGNOSTICS ---");
        }
        // ========================================================= Load SHapes // =========================================================
        private void LoadShapes()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "GTFS", "shapes.txt");
            if (!File.Exists(path)) return;

            var lines = File.ReadAllLines(path);
            if (lines.Length == 0) return;

            var map = ReadHeader(lines[0]);

            var rawPoints = new Dictionary<string, List<(int Seq, double Lat, double Lon)>>();

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var cols = ParseCsvLine(line);

                var shapeId = Get(cols, map, "shape_id");
                var lat = double.Parse(Get(cols, map, "shape_pt_lat", "0"), CultureInfo.InvariantCulture);
                var lon = double.Parse(Get(cols, map, "shape_pt_lon", "0"), CultureInfo.InvariantCulture);
                var seq = int.Parse(Get(cols, map, "shape_pt_sequence", "0"));

                if (!rawPoints.TryGetValue(shapeId, out var list))
                {
                    list = new List<(int, double, double)>();
                    rawPoints[shapeId] = list;
                }

                list.Add((seq, lat, lon));
            }

            foreach (var (shapeId, points) in rawPoints)
            {
                Shapes[shapeId] = points
                    .OrderBy(p => p.Seq)
                    .Select(p => (p.Lat, p.Lon))
                    .ToList();
            }

            Console.WriteLine($"Shapes loaded: {Shapes.Count} shapes.");
        }
        // =========================================================
        // NEXT DEPARTURES
        // =========================================================

        public List<BusDeparture> GetNextDepartures(
            string stopId,
            int count = 5)
        {
            var now = DateTime.Now;
            var activeServices = GetActiveServiceIds(now.Date);

            if (!_stopTimesByStop.TryGetValue(stopId, out var stopTimes))
                return new List<BusDeparture>();

            return stopTimes
                .Where(x => x.DepartureTime >= now.TimeOfDay)
                .Select(x =>
                {
                    if (!_tripsById.TryGetValue(x.TripId, out var trip))
                        return null;

                    if (!activeServices.Contains(trip.ServiceId))
                        return null;

                    if (!_routesById.TryGetValue(trip.RouteId, out var route))
                        return null;

                    return new BusDeparture
                    {
                        Line = route.ShortName,
                        Destination = trip.HeadSign,
                        DepartureTime = x.DepartureTime,
                        MinutesUntilDeparture =
                            Math.Max(0, (int)(x.DepartureTime - now.TimeOfDay).TotalMinutes)
                    };
                })
                .Where(x => x != null)
                .Cast<BusDeparture>()
                .GroupBy(x => new { x.Line, x.Destination, x.DepartureTime })
                .Select(x => x.First())
                .OrderBy(x => x.DepartureTime)
                .Take(count)
                .ToList();
        }


        // =========================================================
        // DEBUG STOP
        // =========================================================

        public void DebugStopDepartures(string stopId)
        {
            var now = DateTime.Now;
            var activeServices = GetActiveServiceIds(now.Date);

            Console.WriteLine($"--- DEBUG: stop_times for stop {stopId} ---");
            Console.WriteLine($"Now: {now}");
            Console.WriteLine($"Active services: {string.Join(",", activeServices)}");

            if (!_stopTimesByStop.TryGetValue(stopId, out var matches))
            {
                Console.WriteLine("No stop_times found.");
                return;
            }

            Console.WriteLine($"Total stop_times rows: {matches.Count}");

            foreach (var stopTime in matches)
            {
                _tripsById.TryGetValue(stopTime.TripId, out var trip);
                _routesById.TryGetValue(trip?.RouteId ?? "", out var route);

                var active = trip != null && activeServices.Contains(trip.ServiceId);

                Console.WriteLine(
                    $"TripId={stopTime.TripId} " +
                    $"Route={route?.ShortName ?? "??"} " +
                    $"HeadSign={trip?.HeadSign ?? "??"} " +
                    $"ServiceId={trip?.ServiceId ?? "??"} " +
                    $"Active={active} " +
                    $"Arr={stopTime.ArrivalTime} " +
                    $"Dep={stopTime.DepartureTime} " +
                    $"Seq={stopTime.StopSequence}");
            }
        }


        // =========================================================
        // ONE-TRANSFER ROUTES (PUBLIC ENTRY POINT)
        // =========================================================

        public List<TransferConnection> FindOneTransferConnections(
            List<string> fromStopIds,
            List<string> toStopIds,
            int maxTransferWaitMinutes = 30)
        {
            var attempts = new List<SearchLimits>
            {
                new SearchLimits { FirstDepartures = 8, TransferStops = 15, SecondDepartures = 5 },
                new SearchLimits { FirstDepartures = 15, TransferStops = 40, SecondDepartures = 8 },
                new SearchLimits { FirstDepartures = 25, TransferStops = 100, SecondDepartures = 12 }
            };

            foreach (var attempt in attempts)
            {
                var result = SearchWithLimits(
                    fromStopIds,
                    toStopIds,
                    maxTransferWaitMinutes,
                    attempt.FirstDepartures,
                    attempt.TransferStops,
                    attempt.SecondDepartures);

                if (result.Count > 0)
                    return result;

                Console.WriteLine(
                    $"No results with limits " +
                    $"({attempt.FirstDepartures}, {attempt.TransferStops}, {attempt.SecondDepartures}) " +
                    $"— widening search...");
            }

            return new List<TransferConnection>();
        }


        // =========================================================
        // ONE-TRANSFER ROUTES (SØGNING MED GIVNE GRÆNSER)
        // =========================================================

        private List<TransferConnection> SearchWithLimits(
            List<string> fromStopIds,
            List<string> toStopIds,
            int maxTransferWaitMinutes,
            int maxFirstDeparturesPerStop,
            int maxTransferStopsPerTrip,
            int maxSecondDeparturesPerTransferStop)
        {
            var now = DateTime.Now;
            var currentTime = now.TimeOfDay;
            var activeServices = GetActiveServiceIds(now.Date);
            var destinationIds = new HashSet<string>(toStopIds);
            var results = new Dictionary<string, TransferConnection>();

            const int MaxResults = 30;

            Console.WriteLine(
                $"Transfer search started. " +
                $"From stops: {fromStopIds.Count}, To stops: {toStopIds.Count}, " +
                $"Limits: {maxFirstDeparturesPerStop}/{maxTransferStopsPerTrip}/{maxSecondDeparturesPerTransferStop}");

            foreach (var fromStopId in fromStopIds)
            {
                if (!_stopTimesByStop.TryGetValue(fromStopId, out var startStopTimes))
                    continue;

                var firstDepartures = startStopTimes
                    .Where(x => x.DepartureTime >= currentTime)
                    .OrderBy(x => x.DepartureTime)
                    .Take(maxFirstDeparturesPerStop)
                    .ToList();

                foreach (var firstStop in firstDepartures)
                {
                    if (!_tripsById.TryGetValue(firstStop.TripId, out var firstTrip))
                        continue;

                    if (!activeServices.Contains(firstTrip.ServiceId))
                        continue;

                    if (!_routesById.TryGetValue(firstTrip.RouteId, out var firstRoute))
                        continue;

                    if (!_stopTimesByTrip.TryGetValue(firstTrip.TripId, out var firstTripStops))
                        continue;

                    var reachesDestination = firstTripStops.Any(x =>
                        x.StopSequence > firstStop.StopSequence &&
                        destinationIds.Contains(x.StopId));

                    if (reachesDestination)
                        continue;

                    var transferStops = firstTripStops
                        .Where(x => x.StopSequence > firstStop.StopSequence)
                        .Where(x => !destinationIds.Contains(x.StopId))
                        .OrderBy(x => x.StopSequence)
                        .Take(maxTransferStopsPerTrip)
                        .ToList();

                    foreach (var transferFromStop in transferStops)
                    {
                        if (!_stopTimesByStop.TryGetValue(transferFromStop.StopId, out var secondStopTimes))
                            continue;

                        var earliestSecondDeparture = transferFromStop.ArrivalTime;

                        var secondDepartures = secondStopTimes
                            .Where(x => x.DepartureTime >= earliestSecondDeparture)
                            .Where(x => x.DepartureTime <= earliestSecondDeparture + TimeSpan.FromMinutes(maxTransferWaitMinutes))
                            .OrderBy(x => x.DepartureTime)
                            .Take(maxSecondDeparturesPerTransferStop)
                            .ToList();

                        foreach (var transferToStop in secondDepartures)
                        {
                            if (transferToStop.TripId == firstStop.TripId)
                                continue;

                            if (!_tripsById.TryGetValue(transferToStop.TripId, out var secondTrip))
                                continue;

                            if (!activeServices.Contains(secondTrip.ServiceId))
                                continue;

                            if (secondTrip.RouteId == firstTrip.RouteId)
                                continue;

                            if (!_routesById.TryGetValue(secondTrip.RouteId, out var secondRoute))
                                continue;

                            if (!_stopTimesByTrip.TryGetValue(transferToStop.TripId, out var secondTripStops))
                                continue;

                            var finalStop = secondTripStops
                                .Where(x => x.StopSequence > transferToStop.StopSequence)
                                .Where(x => destinationIds.Contains(x.StopId))
                                .OrderBy(x => x.ArrivalTime)
                                .FirstOrDefault();

                            if (finalStop == null)
                                continue;

                            var key = string.Join("|", transferToStop.TripId, finalStop.StopId);

                            var candidate = new TransferConnection
                            {
                                FirstRoute = firstRoute,
                                FirstTrip = firstTrip,
                                FirstFromStop = firstStop,
                                TransferFromStop = transferFromStop,
                                SecondRoute = secondRoute,
                                SecondTrip = secondTrip,
                                TransferToStop = transferToStop,
                                FinalToStop = finalStop
                            };

                            if (!results.TryGetValue(key, out var existing))
                            {
                                results[key] = candidate;
                            }
                            else if (candidate.FirstFromStop.DepartureTime > existing.FirstFromStop.DepartureTime)
                            {
                                results[key] = candidate;
                            }

                            if (results.Count >= MaxResults) break;
                        }

                        if (results.Count >= MaxResults) break;
                    }

                    if (results.Count >= MaxResults) break;
                }

                if (results.Count >= MaxResults) break;
            }

            var finalResults = results.Values
                .OrderBy(x => x.FinalToStop.ArrivalTime)
                .ThenBy(x => x.FirstFromStop.DepartureTime)
                .Take(MaxResults)
                .ToList();

            Console.WriteLine($"Transfer search finished. Found: {finalResults.Count}");

            return finalResults;
        }

        // Finder rejser med op til maxTransfers skift, via runde-for-runde
        // ekspansion (a la RAPTOR). Bruger et generøst tidsvindue OG et
        // højt loft på antal afgange for den FØRSTE afgang (runde 0) —
        // fordi et travlt knudepunkt (som en lufthavnsterminal) kan have
        // så mange linjer, at en lavfrekvent men reelt bedre linje ellers
        // bliver skubbet ud af et lavt top-N loft. Senere runder (skift)
        // bruger et strammere vindue og loft, da for mange skiftemuligheder
        // sjældent ændrer den endelige bedste rute.
        public List<Journey> FindConnections(
    List<string> fromStopIds,
    List<string> toStopIds,
    int maxTransfers = 2,
    int initialWaitMinutes = 360,
    int transferWaitMinutes = 90,
    int maxDeparturesPerStop = 10,
    int maxInitialDeparturesPerStop = 40,
            DateTime? departureTime = null)
        {
            var now = departureTime ?? DateTime.Now;
            var activeServices = GetActiveServiceIds(now.Date);
            var destinationIds = new HashSet<string>(toStopIds);

            // "Officiel" tilstand — opdateres KUN ved slutningen af hver runde,
            // aldrig midt i en runde. Det er det, der garanterer at kæderne
            // altid er kronologisk konsistente.
            var bestArrival = new Dictionary<string, TimeSpan>();
            var bestJourney = new Dictionary<string, Journey>();

            var frontier = new Dictionary<string, TimeSpan>();
            foreach (var stopId in fromStopIds)
            {
                frontier[stopId] = now.TimeOfDay;
                bestArrival[stopId] = now.TimeOfDay;
            }

            var completedJourneys = new List<Journey>();

            Console.WriteLine($"[FindConnections] now={now.TimeOfDay}, activeServices={activeServices.Count}");

            for (int round = 0; round <= maxTransfers; round++)
            {
                var waitWindow = round == 0 ? initialWaitMinutes : transferWaitMinutes;
                var departureLimit = round == 0 ? maxInitialDeparturesPerStop : maxDeparturesPerStop;

                // Kandidater fundet i DENNE runde. Flettes ikke ind i den
                // officielle tilstand før hele runden er færdigbehandlet.
                var roundArrivals = new Dictionary<string, TimeSpan>();
                var roundJourneys = new Dictionary<string, Journey>();

                int departuresExamined = 0;
                int stopsWithNoTimetable = 0;

                foreach (var (stopId, arrivalTime) in frontier)
                {
                    if (!_stopTimesByStop.TryGetValue(stopId, out var stopTimes))
                    {
                        stopsWithNoTimetable++;
                        continue;
                    }

                    var departures = stopTimes
                        .Where(st => st.DepartureTime >= arrivalTime)
                        .Where(st => st.DepartureTime <= arrivalTime + TimeSpan.FromMinutes(waitWindow))
                        .Where(st =>
                            _tripsById.TryGetValue(st.TripId, out var t) &&
                            activeServices.Contains(t.ServiceId))
                        .OrderBy(st => st.DepartureTime)
                        .Take(departureLimit)
                        .ToList();

                    departuresExamined += departures.Count;

                    foreach (var departure in departures)
                    {
                        if (!_tripsById.TryGetValue(departure.TripId, out var trip)) continue;
                        if (!_routesById.TryGetValue(trip.RouteId, out var route)) continue;
                        if (!_stopTimesByTrip.TryGetValue(departure.TripId, out var tripStops)) continue;

                        var downstream = tripStops.Where(ts => ts.StopSequence > departure.StopSequence);

                        foreach (var arrival in downstream)
                        {
                            // Sammenlign mod den OFFICIELLE bestArrival (forrige rundes
                            // resultat) — og mod hvad DENNE runde selv allerede har fundet
                            // for dette stop — men ALDRIG brug denne rundes halvfærdige
                            // fund til at bygge videre på kæder.
                            if (bestArrival.TryGetValue(arrival.StopId, out var officialExisting) &&
                                officialExisting <= arrival.ArrivalTime)
                                continue;

                            if (roundArrivals.TryGetValue(arrival.StopId, out var roundExisting) &&
                                roundExisting <= arrival.ArrivalTime)
                                continue;

                            var leg = new JourneyLeg
                            {
                                Route = route,
                                Trip = trip,
                                FromStop = departure,
                                ToStop = arrival
                            };

                            // VIGTIGT: bygger videre på bestJourney[stopId] SOM DEN VAR
                            // VED RUNDENS START — garanteret uændret gennem hele runden,
                            // så kæden altid matcher den arrivalTime, vi filtrerede med.
                            var journeySoFar = bestJourney.TryGetValue(stopId, out var prevJourney)
                                ? new Journey { Legs = new List<JourneyLeg>(prevJourney.Legs) { leg } }
                                : new Journey { Legs = new List<JourneyLeg> { leg } };

                            roundArrivals[arrival.StopId] = arrival.ArrivalTime;
                            roundJourneys[arrival.StopId] = journeySoFar;

                            if (destinationIds.Contains(arrival.StopId))
                                completedJourneys.Add(journeySoFar);
                        }
                    }
                }

                // Flet KUN ind i den officielle tilstand, nu hvor runden er helt færdig.
                foreach (var (stopId, time) in roundArrivals)
                {
                    bestArrival[stopId] = time;
                    bestJourney[stopId] = roundJourneys[stopId];
                }

                Console.WriteLine(
                    $"[FindConnections] Round {round}: " +
                    $"frontier={frontier.Count} stops, waitWindow={waitWindow}min, departureLimit={departureLimit}, " +
                    $"activeDeparturesUsed={departuresExamined}, stopsWithNoTimetable={stopsWithNoTimetable}, " +
                    $"nextFrontier={roundArrivals.Count} stops, completedJourneys={completedJourneys.Count}");

                if (completedJourneys.Count > 0)
                    break;

                frontier = roundArrivals;
            }

            return completedJourneys
                .OrderBy(j => j.ArrivalTime)
                .ThenBy(j => j.TransferCount)
                .Take(10)
                .ToList();
        }
        // =========================================================
        // FALLBACK: FIND NÆRMESTE DATO MED AKTIVE SERVICES
        // =========================================================
        //
        // Nyttig når GTFS-feeden kun dækker et smalt datointerval
        // (typisk for test-/demo-uddrag). I stedet for altid at bruge
        // DateTime.Now blindt, kan planlæggeren falde tilbage på den
        // nærmeste dato, der faktisk har data.
        //
        // =========================================================

        public DateTime? FindNearestDateWithActiveServices(
            DateTime preferredDate,
            int searchRangeDays = 14)
        {
            for (int offset = 0; offset <= searchRangeDays; offset++)
            {
                var forward = preferredDate.AddDays(offset);
                if (GetActiveServiceIds(forward).Count > 0)
                    return forward;

                if (offset > 0)
                {
                    var backward = preferredDate.AddDays(-offset);
                    if (GetActiveServiceIds(backward).Count > 0)
                        return backward;
                }
            }

            return null;
        }

        // Finder stop, hvis navn indikerer et knudepunkt (intercambiador/omstigningssted),
        // indenfor en given radius. Disse bør altid indgå som kandidater i rejsesøgning,
        // selv hvis de ikke er blandt de N geometrisk nærmeste — fordi et knudepunkt typisk
        // betjenes af langt flere linjer end et almindeligt stoppested, og derfor ofte er
        // den reelle bedste indgang/udgang til et rejseplans-netværk i et byområde.
        public List<BusStop> GetNearbyHubStops(
            double latitude,
            double longitude,
            double maxRadiusMeters = 1500)
        {
            var hubKeywords = new[] { "INTERCAMBIADOR", "ESTACION", "ESTACIÓN", "AEROPUERTO" };

            var hubs = Stops
                .Where(s => hubKeywords.Any(k => s.Name.Contains(k, StringComparison.OrdinalIgnoreCase)))
                .Select(stop => new
                {
                    Stop = stop,
                    Distance = GetDistance(latitude, longitude, stop.Latitude, stop.Longitude)
                })
                .Where(x => x.Distance <= maxRadiusMeters)
                .OrderBy(x => x.Distance)
                .Select(x => x.Stop)
                .ToList();

            return DeduplicateByProximity(hubs, 50);
        }

        // Finder stop, der strukturelt fungerer som knudepunkter (mange linjer
        // har dem som endestation), indenfor en given radius — uafhængigt af
        // navn. Supplerer GetNearbyHubStops, som kun matcher kendte navnemønstre.
        public List<BusStop> GetStructuralHubStops(
            double latitude,
            double longitude,
            double maxRadiusMeters = 1500,
            int minRouteCount = 3)
        {
            var hubs = _routeCountByTerminalStop
                .Where(kv => kv.Value >= minRouteCount)
                .Select(kv => GetStopById(kv.Key))
                .Where(s => s != null)
                .Select(s => new
                {
                    Stop = s!,
                    Distance = GetDistance(latitude, longitude, s!.Latitude, s.Longitude)
                })
                .Where(x => x.Distance <= maxRadiusMeters)
                .OrderBy(x => x.Distance)
                .Select(x => x.Stop)
                .ToList();

            return DeduplicateByProximity(hubs, 50);
        }

        // =========================================================
        // CSV HELPERS
        // =========================================================

        private static Dictionary<string, int> ReadHeader(string headerLine)
        {
            var columns = ParseCsvLine(headerLine);
            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < columns.Length; i++)
                map[columns[i].Trim()] = i;

            return map;
        }

        private static string[] ParseCsvLine(string line)
        {
            var result = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            foreach (var c in line)
            {
                if (c == '"')
                    inQuotes = !inQuotes;
                else if (c == ',' && !inQuotes)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
                else
                    current.Append(c);
            }

            result.Add(current.ToString());
            return result.ToArray();
        }

        private static string Get(string[] cols, Dictionary<string, int> map, string column, string fallback = "")
        {
            if (map.TryGetValue(column, out var index) && index < cols.Length)
                return cols[index];

            return fallback;
        }


        // =========================================================
        // LOADERS
        // =========================================================

        private void LoadStops()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "GTFS", "stops.txt");
            if (!File.Exists(path)) return;

            var lines = File.ReadAllLines(path);
            if (lines.Length == 0) return;

            var map = ReadHeader(lines[0]);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var cols = ParseCsvLine(line);

                Stops.Add(new BusStop
                {
                    StopId = Get(cols, map, "stop_id"),
                    Name = Get(cols, map, "stop_name"),
                    Latitude = double.Parse(Get(cols, map, "stop_lat", "0"), CultureInfo.InvariantCulture),
                    Longitude = double.Parse(Get(cols, map, "stop_lon", "0"), CultureInfo.InvariantCulture)
                });
            }
        }

        private void LoadRoutes()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "GTFS", "routes.txt");
            if (!File.Exists(path)) return;

            var lines = File.ReadAllLines(path);
            if (lines.Length == 0) return;

            var map = ReadHeader(lines[0]);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var cols = ParseCsvLine(line);

                Routes.Add(new BusRoute
                {
                    RouteId = Get(cols, map, "route_id"),
                    ShortName = Get(cols, map, "route_short_name"),
                    LongName = Get(cols, map, "route_long_name")
                });
            }
        }

        private void LoadTrips()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "GTFS", "trips.txt");
            if (!File.Exists(path)) return;

            var lines = File.ReadAllLines(path);
            if (lines.Length == 0) return;

            var map = ReadHeader(lines[0]);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var cols = ParseCsvLine(line);

                Trips.Add(new BusTrip
                {
                    RouteId = Get(cols, map, "route_id"),
                    TripId = Get(cols, map, "trip_id"),
                    HeadSign = Get(cols, map, "trip_headsign"),
                    ServiceId = Get(cols, map, "service_id"),
                    ShapeId = Get(cols, map, "shape_id")
                });
            }
        }

        private void LoadStopTimes()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "GTFS", "stop_times.txt");
            if (!File.Exists(path)) return;

            var lines = File.ReadAllLines(path);
            if (lines.Length == 0) return;

            var map = ReadHeader(lines[0]);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var cols = ParseCsvLine(line);

                StopTimes.Add(new TripStop
                {
                    TripId = Get(cols, map, "trip_id"),
                    ArrivalTime = ParseGtfsTime(Get(cols, map, "arrival_time", "00:00:00")),
                    DepartureTime = ParseGtfsTime(Get(cols, map, "departure_time", "00:00:00")),
                    StopId = Get(cols, map, "stop_id"),
                    StopSequence = int.Parse(Get(cols, map, "stop_sequence", "0"))
                });
            }
        }

        private void LoadCalendar()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "GTFS", "calendar.txt");
            if (!File.Exists(path)) return;

            var lines = File.ReadAllLines(path);
            if (lines.Length == 0) return;

            var map = ReadHeader(lines[0]);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var cols = ParseCsvLine(line);

                Calendars.Add(new BusCalendar
                {
                    ServiceId = Get(cols, map, "service_id"),
                    Monday = Get(cols, map, "monday") == "1",
                    Tuesday = Get(cols, map, "tuesday") == "1",
                    Wednesday = Get(cols, map, "wednesday") == "1",
                    Thursday = Get(cols, map, "thursday") == "1",
                    Friday = Get(cols, map, "friday") == "1",
                    Saturday = Get(cols, map, "saturday") == "1",
                    Sunday = Get(cols, map, "sunday") == "1",
                    StartDate = ParseGtfsDate(Get(cols, map, "start_date")),
                    EndDate = ParseGtfsDate(Get(cols, map, "end_date"))
                });
            }
        }

        private void LoadCalendarDates()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "GTFS", "calendar_dates.txt");
            if (!File.Exists(path)) return;

            var lines = File.ReadAllLines(path);
            if (lines.Length == 0) return;

            var map = ReadHeader(lines[0]);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var cols = ParseCsvLine(line);

                CalendarExceptions.Add(new BusCalendarException
                {
                    ServiceId = Get(cols, map, "service_id"),
                    Date = ParseGtfsDate(Get(cols, map, "date")),
                    ExceptionType = int.Parse(Get(cols, map, "exception_type", "0"))
                });
            }
        }

        private static DateTime ParseGtfsDate(string date)
        {
            if (string.IsNullOrWhiteSpace(date) || date.Length != 8)
                return DateTime.MinValue;

            return DateTime.ParseExact(date, "yyyyMMdd", CultureInfo.InvariantCulture);
        }

        private static TimeSpan ParseGtfsTime(string time)
        {
            var parts = time.Split(':');
            if (parts.Length != 3) return TimeSpan.Zero;

            return new TimeSpan(int.Parse(parts[0]), int.Parse(parts[1]), int.Parse(parts[2]));
        }


        // =========================================================
        // ACTIVE SERVICES
        // =========================================================

        public HashSet<string> GetActiveServiceIds(DateTime date)
        {
            var active = new HashSet<string>();

            foreach (var calendar in Calendars)
            {
                if (date < calendar.StartDate || date > calendar.EndDate)
                    continue;

                bool runsToday = date.DayOfWeek switch
                {
                    DayOfWeek.Monday => calendar.Monday,
                    DayOfWeek.Tuesday => calendar.Tuesday,
                    DayOfWeek.Wednesday => calendar.Wednesday,
                    DayOfWeek.Thursday => calendar.Thursday,
                    DayOfWeek.Friday => calendar.Friday,
                    DayOfWeek.Saturday => calendar.Saturday,
                    DayOfWeek.Sunday => calendar.Sunday,
                    _ => false
                };

                if (runsToday)
                    active.Add(calendar.ServiceId);
            }

            foreach (var exception in CalendarExceptions.Where(x => x.Date.Date == date.Date))
            {
                if (exception.ExceptionType == 1)
                    active.Add(exception.ServiceId);
                else if (exception.ExceptionType == 2)
                    active.Remove(exception.ServiceId);
            }

            return active;
        }


        // =========================================================
        // STOP-SØGNING (autocomplete)
        // =========================================================

        public List<BusStop> SearchStopsByName(string query, int count = 10)
        {
            if (string.IsNullOrWhiteSpace(query))
                return new List<BusStop>();

            var matches = Stops
                .Where(s => s.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                .OrderBy(s => s.Name)
                .ToList();

            return DeduplicateByProximity(matches, 50)
                .Take(count)
                .ToList();
        }

        private List<BusStop> DeduplicateByProximity(List<BusStop> stops, double mergeDistanceMeters)
        {
            var result = new List<BusStop>();
            var used = new HashSet<string>();

            foreach (var stop in stops)
            {
                if (used.Contains(stop.StopId)) continue;

                var cluster = stops
                    .Where(s =>
                        !used.Contains(s.StopId) &&
                        s.Name == stop.Name &&
                        GetDistance(stop.Latitude, stop.Longitude, s.Latitude, s.Longitude) <= mergeDistanceMeters)
                    .ToList();

                foreach (var s in cluster)
                    used.Add(s.StopId);

                result.Add(cluster.First());
            }

            return result;
        }


        // =========================================================
        // GANGBARE STOP (erstatter "5 nærmeste" med radius + gangtid)
        // =========================================================

        public class NearbyStopWithWalk
        {
            public required BusStop Stop { get; set; }
            public double WalkDistanceMeters { get; set; }
            public double WalkMinutes { get; set; }
        }

        // Gennemsnitlig ganghastighed: ca. 4,5 km/t ≈ 75 meter/minut
        private const double WalkingMetersPerMinute = 75.0;

        // Finder alle stop indenfor rimelig gangafstand fra et punkt.
        // Bruges til selve rejseplanlægningen (first/last mile) —
        // ikke til autocomplete/søgefelter (se SearchStopsByName).
        public List<NearbyStopWithWalk> GetWalkableStops(
    double latitude,
    double longitude,
    double maxRadiusMeters = 800,
    int maxCount = 10)
        {
            var radius = maxRadiusMeters;
            List<BusStop> deduped;

            do
            {
                var candidates = Stops
                    .Select(stop => new { Stop = stop, Distance = GetDistance(latitude, longitude, stop.Latitude, stop.Longitude) })
                    .Where(x => x.Distance <= radius)
                    .OrderBy(x => x.Distance)
                    .Select(x => x.Stop)
                    .ToList();

                deduped = DeduplicateByProximity(candidates, 50);

                if (deduped.Count >= 3 || radius >= 5000)
                    break;

                radius *= 2; // fordobl radius og prøv igen, hvis for få stop findes
            }
            while (true);

            return deduped
                .Take(maxCount)
                .Select(stop =>
                {
                    var distance = GetDistance(latitude, longitude, stop.Latitude, stop.Longitude);
                    return new NearbyStopWithWalk { Stop = stop, WalkDistanceMeters = distance, WalkMinutes = distance / WalkingMetersPerMinute };
                })
                .ToList();
        }

        // Bevaret for bagudkompatibilitet med eksisterende kald (f.eks. GTFSController /nearby)
        public List<BusStop> GetNearbyStops(double latitude, double longitude, int count, double maxRadiusMeters)
        {
            return GetWalkableStops(latitude, longitude, maxRadiusMeters, count)
                .Select(x => x.Stop)
                .ToList();
        }


        // =========================================================
        // OFFENTLIGE OPSLAG (bruges af TripPlannerService/RouteService)
        // =========================================================

        public List<TripStop> GetStopTimesForStop(string stopId)
        {
            return _stopTimesByStop.TryGetValue(stopId, out var times) ? times : new List<TripStop>();
        }

        public List<TripStop> GetStopTimesForTrip(string tripId)
        {
            return _stopTimesByTrip.TryGetValue(tripId, out var times) ? times : new List<TripStop>();
        }

        public BusStop? GetStopById(string stopId)
        {
            return _stopsById.TryGetValue(stopId, out var stop) ? stop : null;
        }

        public BusTrip? GetTripById(string tripId)
        {
            return _tripsById.TryGetValue(tripId, out var trip) ? trip : null;
        }

        public BusRoute? GetRouteById(string routeId)
        {
            return _routesById.TryGetValue(routeId, out var route) ? route : null;
        }


        // =========================================================
        // HAVERSINE
        // =========================================================

        public static double GetDistance(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371000;

            var dLat = DegreesToRadians(lat2 - lat1);
            var dLon = DegreesToRadians(lon2 - lon1);

            var a =
                Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(DegreesToRadians(lat1)) * Math.Cos(DegreesToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            return R * c;
        }

        private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;
    }
}