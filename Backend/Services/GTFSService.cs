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

        public List<Frequency> Frequencies { get; } = new List<Frequency>();

        public Dictionary<string, List<(double Lat, double Lon)>> Shapes { get; } =
            new Dictionary<string, List<(double Lat, double Lon)>>();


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
            // Bus (TITSA)
            LoadStops("GTFS", "");
            LoadRoutes("GTFS", "");
            LoadTrips("GTFS", "");
            LoadStopTimes("GTFS", "");
            LoadCalendar("GTFS", "");
            LoadCalendarDates("GTFS", "");
            LoadShapes("GTFS", "");

            // Tram (Metrotenerife) — præfikset så ID'er aldrig kolliderer med bus-feedet
            LoadStops("GTFS-Tram", "tram_");
            LoadRoutes("GTFS-Tram", "tram_");
            LoadTrips("GTFS-Tram", "tram_");
            LoadStopTimes("GTFS-Tram", "tram_");
            LoadCalendar("GTFS-Tram", "tram_");
            LoadCalendarDates("GTFS-Tram", "tram_");
            LoadShapes("GTFS-Tram", "tram_");
            LoadFrequencies("GTFS-Tram", "tram_");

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

            ExpandFrequencyBasedTrips();

            BuildHubIndex();
            RunStartupDiagnostics();
        }


        // =========================================================
        // STARTUP DIAGNOSTICS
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
                Console.WriteLine("WARNING: Ingen service_id fra trips.txt matcher calendar.txt eller calendar_dates.txt.");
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
                        $"WARNING: Dags dato ({today:yyyy-MM-dd}) ligger UDENFOR det datointerval, calendar_dates.txt dækker.");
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
        // LOADERS (bus + tram, samme kode, forskellig mappe/præfiks)
        // =========================================================

        private void LoadStops(string folderName, string idPrefix)
        {
            var path = Path.Combine(AppContext.BaseDirectory, folderName, "stops.txt");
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
                    StopId = idPrefix + Get(cols, map, "stop_id"),
                    Name = Get(cols, map, "stop_name"),
                    Latitude = double.Parse(Get(cols, map, "stop_lat", "0"), CultureInfo.InvariantCulture),
                    Longitude = double.Parse(Get(cols, map, "stop_lon", "0"), CultureInfo.InvariantCulture)
                });
            }
        }

        private void LoadRoutes(string folderName, string idPrefix)
        {
            var path = Path.Combine(AppContext.BaseDirectory, folderName, "routes.txt");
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
                    RouteId = idPrefix + Get(cols, map, "route_id"),
                    ShortName = Get(cols, map, "route_short_name"),
                    LongName = Get(cols, map, "route_long_name"),
                    RouteType = int.Parse(Get(cols, map, "route_type", "3"))
                });
            }
        }

        private void LoadTrips(string folderName, string idPrefix)
        {
            var path = Path.Combine(AppContext.BaseDirectory, folderName, "trips.txt");
            if (!File.Exists(path)) return;

            var lines = File.ReadAllLines(path);
            if (lines.Length == 0) return;

            var map = ReadHeader(lines[0]);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var cols = ParseCsvLine(line);

                var rawShapeId = Get(cols, map, "shape_id");

                Trips.Add(new BusTrip
                {
                    RouteId = idPrefix + Get(cols, map, "route_id"),
                    TripId = idPrefix + Get(cols, map, "trip_id"),
                    HeadSign = Get(cols, map, "trip_headsign"),
                    ServiceId = idPrefix + Get(cols, map, "service_id"),
                    ShapeId = string.IsNullOrWhiteSpace(rawShapeId) ? "" : idPrefix + rawShapeId
                });
            }
        }

        private void LoadStopTimes(string folderName, string idPrefix)
        {
            var path = Path.Combine(AppContext.BaseDirectory, folderName, "stop_times.txt");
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
                    TripId = idPrefix + Get(cols, map, "trip_id"),
                    ArrivalTime = ParseGtfsTime(Get(cols, map, "arrival_time", "00:00:00")),
                    DepartureTime = ParseGtfsTime(Get(cols, map, "departure_time", "00:00:00")),
                    StopId = idPrefix + Get(cols, map, "stop_id"),
                    StopSequence = int.Parse(Get(cols, map, "stop_sequence", "0"))
                });
            }
        }

        private void LoadCalendar(string folderName, string idPrefix)
        {
            var path = Path.Combine(AppContext.BaseDirectory, folderName, "calendar.txt");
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
                    ServiceId = idPrefix + Get(cols, map, "service_id"),
                    Monday = Get(cols, map, "monday") == "1",
                    Tuesday = Get(cols, map, "tuesday") == "1",
                    Wednesday = Get(cols, map, "wednesday") == "1",
                    Thursday = Get(cols, map, "thursday") == "1",
                    Friday = Get(cols, map, "friday") == "1",
                    Saturday = Get(cols, map, "saturday") == "1",
                    Sunday = Get(cols, map, "sunday") == "1",
                    StartDate = ParseGtfsDate(Get(cols, map, "start_date")),
                    EndDate = ParseGtfsDate(Get(cols, map, "end_date")),
                    IgnoreDateRange = idPrefix == "tram_"


                });
            }
        }

        private void LoadCalendarDates(string folderName, string idPrefix)
        {
            var path = Path.Combine(AppContext.BaseDirectory, folderName, "calendar_dates.txt");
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
                    ServiceId = idPrefix + Get(cols, map, "service_id"),
                    Date = ParseGtfsDate(Get(cols, map, "date")),
                    ExceptionType = int.Parse(Get(cols, map, "exception_type", "0"))
                });
            }
        }

        private void LoadShapes(string folderName, string idPrefix)
        {
            var path = Path.Combine(AppContext.BaseDirectory, folderName, "shapes.txt");
            if (!File.Exists(path)) return;

            var lines = File.ReadAllLines(path);
            if (lines.Length == 0) return;

            var map = ReadHeader(lines[0]);

            var rawPoints = new Dictionary<string, List<(int Seq, double Lat, double Lon)>>();

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var cols = ParseCsvLine(line);

                var shapeId = idPrefix + Get(cols, map, "shape_id");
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

            Console.WriteLine($"Shapes loaded so far ({folderName}): {Shapes.Count} total.");
        }

        //LoadFrequences Metode//
        private void LoadFrequencies(string folderName, string idPrefix)
        {
            var path = Path.Combine(AppContext.BaseDirectory, folderName, "frequencies.txt");
            if (!File.Exists(path)) return;

            var lines = File.ReadAllLines(path);
            if (lines.Length == 0) return;

            var map = ReadHeader(lines[0]);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var cols = ParseCsvLine(line);

                Frequencies.Add(new Frequency
                {
                    TripId = idPrefix + Get(cols, map, "trip_id"),
                    StartTime = ParseGtfsTime(Get(cols, map, "start_time", "00:00:00")),
                    EndTime = ParseGtfsTime(Get(cols, map, "end_time", "00:00:00")),
                    HeadwaySecs = int.Parse(Get(cols, map, "headway_secs", "0"))
                });
            }

            Console.WriteLine($"Frequencies loaded so far ({folderName}): {Frequencies.Count} total.");
        }


        private void ExpandFrequencyBasedTrips()
        {
            var generatedStopTimes = new List<TripStop>();
            var generatedTrips = new List<BusTrip>();
            var frequencyTripIds = new HashSet<string>(Frequencies.Select(f => f.TripId));

            foreach (var group in Frequencies.GroupBy(f => f.TripId))
            {
                var baseTripId = group.Key;

                if (!_stopTimesByTrip.TryGetValue(baseTripId, out var templateStops) || templateStops.Count == 0)
                    continue;

                if (!_tripsById.TryGetValue(baseTripId, out var baseTrip))
                    continue;

                var templateStart = templateStops.First().DepartureTime;
                int instanceIndex = 0;

                foreach (var freq in group)
                {
                    for (var departureOffset = freq.StartTime;
                         departureOffset < freq.EndTime;
                         departureOffset += TimeSpan.FromSeconds(freq.HeadwaySecs))
                    {
                        var shift = departureOffset - templateStart;

                        // Unikt TripId per genereret afgang — forhindrer at
                        // forskellige kørsler af samme linje blandes sammen
                        // under samme TripId-nøgle i _stopTimesByTrip.
                        var instanceTripId = $"{baseTripId}#{instanceIndex++}";

                        generatedTrips.Add(new BusTrip
                        {
                            TripId = instanceTripId,
                            RouteId = baseTrip.RouteId,
                            HeadSign = baseTrip.HeadSign,
                            ServiceId = baseTrip.ServiceId,
                            ShapeId = baseTrip.ShapeId
                        });

                        foreach (var stop in templateStops)
                        {
                            generatedStopTimes.Add(new TripStop
                            {
                                TripId = instanceTripId,
                                StopId = stop.StopId,
                                StopSequence = stop.StopSequence,
                                ArrivalTime = stop.ArrivalTime + shift,
                                DepartureTime = stop.DepartureTime + shift
                            });
                        }
                    }
                }
            }

            if (generatedStopTimes.Count == 0)
                return;

            // Fjern de oprindelige skabelon-rækker/trips
            StopTimes.RemoveAll(st => frequencyTripIds.Contains(st.TripId));
            Trips.RemoveAll(t => frequencyTripIds.Contains(t.TripId));

            StopTimes.AddRange(generatedStopTimes);
            Trips.AddRange(generatedTrips);

            // Genopbyg ALLE påvirkede indekser
            _tripsById.Clear();
            foreach (var trip in Trips)
                _tripsById[trip.TripId] = trip;

            _stopTimesByTrip.Clear();
            _stopTimesByStop.Clear();

            foreach (var g in StopTimes.GroupBy(x => x.TripId))
                _stopTimesByTrip[g.Key] = g.OrderBy(x => x.StopSequence).ToList();

            foreach (var g in StopTimes.GroupBy(x => x.StopId))
                _stopTimesByStop[g.Key] = g.OrderBy(x => x.DepartureTime).ToList();

            Console.WriteLine(
                $"Expanded {frequencyTripIds.Count} frequency-based trips into " +
                $"{generatedTrips.Count} synthetic trip instances ({generatedStopTimes.Count} stop_times).");
        }

        // =========================================================
        // GTFS DATE / TIME
        // =========================================================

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
                if (!calendar.IgnoreDateRange &&
         (date < calendar.StartDate || date > calendar.EndDate))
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
        // NEXT DEPARTURES
        // =========================================================

        public List<BusDeparture> GetNextDepartures(string stopId, int count = 5)
        {
            var now = DateTime.Now;
            var activeServices = GetActiveServiceIds(now.Date);

            if (!_stopTimesByStop.TryGetValue(stopId, out var stopTimes))
                return new List<BusDeparture>();

            return stopTimes
                .Where(x => x.DepartureTime >= now.TimeOfDay)
                .Select(x =>
                {
                    if (!_tripsById.TryGetValue(x.TripId, out var trip)) return null;
                    if (!activeServices.Contains(trip.ServiceId)) return null;
                    if (!_routesById.TryGetValue(trip.RouteId, out var route)) return null;

                    return new BusDeparture
                    {
                        Line = route.ShortName,
                        Destination = trip.HeadSign,
                        DepartureTime = x.DepartureTime,
                        MinutesUntilDeparture = Math.Max(0, (int)(x.DepartureTime - now.TimeOfDay).TotalMinutes)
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
        // GANGBARE STOP
        // =========================================================

        public class NearbyStopWithWalk
        {
            public required BusStop Stop { get; set; }
            public double WalkDistanceMeters { get; set; }
            public double WalkMinutes { get; set; }
        }

        private const double WalkingMetersPerMinute = 75.0;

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

                radius *= 2;
            }
            while (true);

            return deduped
                .Take(maxCount)
                .Select(stop =>
                {
                    var distance = GetDistance(latitude, longitude, stop.Latitude, stop.Longitude);
                    return new NearbyStopWithWalk
                    {
                        Stop = stop,
                        WalkDistanceMeters = distance,
                        WalkMinutes = distance / WalkingMetersPerMinute
                    };
                })
                .ToList();
        }

        public List<BusStop> GetNearbyStops(double latitude, double longitude, int count, double maxRadiusMeters)
        {
            return GetWalkableStops(latitude, longitude, maxRadiusMeters, count)
                .Select(x => x.Stop)
                .ToList();
        }


        // =========================================================
        // HUB-DETEKTION (navnebaseret)
        // =========================================================

        public List<BusStop> GetNearbyHubStops(
            double latitude,
            double longitude,
            double maxRadiusMeters = 1500)
        {
            var hubKeywords = new[] {
                "INTERCAMBIADOR", "ESTACION", "ESTACIÓN", "AEROPUERTO",
                "EMP.", "EMPALME"
            };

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


        // =========================================================
        // HUB-DETEKTION (strukturel)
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


        // Finder de nærmeste tram-stop indenfor en given radius, uafhængigt
        // af den generelle "N nærmeste"-udvælgelse. Nødvendig fordi tram-stop
        // (kun ~25 stk.) ofte drukner blandt de langt flere bus-stop i samme
        // område, og derfor aldrig bliver valgt som kandidat af GetWalkableStops.
        public List<BusStop> GetNearbyTramStops(
            double latitude,
            double longitude,
            double maxRadiusMeters = 1000,
            int maxCount = 3)
        {
            return Stops
                .Where(s => s.StopId.StartsWith("tram_"))
                .Select(stop => new
                {
                    Stop = stop,
                    Distance = GetDistance(latitude, longitude, stop.Latitude, stop.Longitude)
                })
                .Where(x => x.Distance <= maxRadiusMeters)
                .OrderBy(x => x.Distance)
                .Take(maxCount)
                .Select(x => x.Stop)
                .ToList();
        }


        // =========================================================
        // OFFENTLIGE OPSLAG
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
        // ET-SKIFT FORBINDELSER (ældre algoritme, bevaret til debug)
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
                    fromStopIds, toStopIds, maxTransferWaitMinutes,
                    attempt.FirstDepartures, attempt.TransferStops, attempt.SecondDepartures);

                if (result.Count > 0)
                    return result;
            }

            return new List<TransferConnection>();
        }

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
                    if (!_tripsById.TryGetValue(firstStop.TripId, out var firstTrip)) continue;
                    if (!activeServices.Contains(firstTrip.ServiceId)) continue;
                    if (!_routesById.TryGetValue(firstTrip.RouteId, out var firstRoute)) continue;
                    if (!_stopTimesByTrip.TryGetValue(firstTrip.TripId, out var firstTripStops)) continue;

                    var reachesDestination = firstTripStops.Any(x =>
                        x.StopSequence > firstStop.StopSequence && destinationIds.Contains(x.StopId));

                    if (reachesDestination) continue;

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
                            if (transferToStop.TripId == firstStop.TripId) continue;
                            if (!_tripsById.TryGetValue(transferToStop.TripId, out var secondTrip)) continue;
                            if (!activeServices.Contains(secondTrip.ServiceId)) continue;
                            if (secondTrip.RouteId == firstTrip.RouteId) continue;
                            if (!_routesById.TryGetValue(secondTrip.RouteId, out var secondRoute)) continue;
                            if (!_stopTimesByTrip.TryGetValue(transferToStop.TripId, out var secondTripStops)) continue;

                            var finalStop = secondTripStops
                                .Where(x => x.StopSequence > transferToStop.StopSequence)
                                .Where(x => destinationIds.Contains(x.StopId))
                                .OrderBy(x => x.ArrivalTime)
                                .FirstOrDefault();

                            if (finalStop == null) continue;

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
                                results[key] = candidate;
                            else if (candidate.FirstFromStop.DepartureTime > existing.FirstFromStop.DepartureTime)
                                results[key] = candidate;

                            if (results.Count >= MaxResults) break;
                        }

                        if (results.Count >= MaxResults) break;
                    }

                    if (results.Count >= MaxResults) break;
                }

                if (results.Count >= MaxResults) break;
            }

            return results.Values
                .OrderBy(x => x.FinalToStop.ArrivalTime)
                .ThenBy(x => x.FirstFromStop.DepartureTime)
                .Take(MaxResults)
                .ToList();
        }


        // =========================================================
        // FLERE-SKIFT FORBINDELSER (RAPTOR-lignende)
        // =========================================================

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

                if (completedJourneys.Count > 3)
                    break;

                frontier = roundArrivals;
            }

            return completedJourneys
                .OrderBy(j => j.ArrivalTime)
                .ThenBy(j => j.TransferCount)
                .Take(10)
                .ToList();
        }
    }
}