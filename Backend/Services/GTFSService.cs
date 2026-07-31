using System.Globalization;
using Backend.Models;

namespace Backend.Services
{
    public class GTFSService
    {
        public List<BusStop> Stops { get; } = new();
        public List<TripStop> StopTimes { get; } = new();
        public List<BusRoute> Routes { get; } = new();
        public List<BusTrip> Trips { get; } = new();

        private readonly Dictionary<string, BusTrip> _tripsById = new();
        private readonly Dictionary<string, BusRoute> _routesById = new();

        public GTFSService()
        {
            LoadStops();
            LoadRoutes();
            LoadTrips();
            LoadStopTimes();

            BuildIndexes();
        }

        // =========================================================
        // LOAD GTFS DATA
        // =========================================================

        private void LoadStops()
        {
            var path = Path.Combine(
                AppContext.BaseDirectory,
                "GTFS",
                "stops.txt");

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    $"GTFS stops.txt not found: {path}");
            }

            var lines = File.ReadAllLines(path);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var cols = line.Split(',');

                if (cols.Length < 4)
                    continue;

                Stops.Add(new BusStop
                {
                    StopId = cols[0],
                    Name = cols[1],

                    Latitude = double.Parse(
                        cols[2],
                        CultureInfo.InvariantCulture),

                    Longitude = double.Parse(
                        cols[3],
                        CultureInfo.InvariantCulture)
                });
            }
        }

        private void LoadRoutes()
        {
            var path = Path.Combine(
                AppContext.BaseDirectory,
                "GTFS",
                "routes.txt");

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    $"GTFS routes.txt not found: {path}");
            }

            var lines = File.ReadAllLines(path);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var cols = line.Split(',');

                if (cols.Length < 4)
                    continue;

                Routes.Add(new BusRoute
                {
                    RouteId = cols[0],
                    ShortName = cols[2],
                    LongName = cols[3]
                });
            }
        }

        private void LoadTrips()
        {
            var path = Path.Combine(
                AppContext.BaseDirectory,
                "GTFS",
                "trips.txt");

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    $"GTFS trips.txt not found: {path}");
            }

            var lines = File.ReadAllLines(path);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var cols = line.Split(',');

                if (cols.Length < 4)
                    continue;

                Trips.Add(new BusTrip
                {
                    RouteId = cols[0],
                    TripId = cols[2],
                    HeadSign = cols[3]
                });
            }
        }

        private void LoadStopTimes()
        {
            var path = Path.Combine(
                AppContext.BaseDirectory,
                "GTFS",
                "stop_times.txt");

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    $"GTFS stop_times.txt not found: {path}");
            }

            var lines = File.ReadAllLines(path);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var cols = line.Split(',');

                if (cols.Length < 5)
                    continue;

                StopTimes.Add(new TripStop
                {
                    TripId = cols[0],

                    ArrivalTime =
                        ParseGtfsTime(cols[1]),

                    DepartureTime =
                        ParseGtfsTime(cols[2]),

                    StopId = cols[3],

                    StopSequence =
                        int.Parse(cols[4])
                });
            }
        }

        // =========================================================
        // INDEXES
        // =========================================================

        private void BuildIndexes()
        {
            _tripsById.Clear();
            _routesById.Clear();

            foreach (var trip in Trips)
            {
                _tripsById[trip.TripId] = trip;
            }

            foreach (var route in Routes)
            {
                _routesById[route.RouteId] = route;
            }
        }

        // =========================================================
        // GTFS TIME
        // =========================================================

        private static TimeSpan ParseGtfsTime(string time)
        {
            var parts = time.Split(':');

            if (parts.Length != 3)
            {
                throw new FormatException(
                    $"Invalid GTFS time: {time}");
            }

            var hours = int.Parse(parts[0]);
            var minutes = int.Parse(parts[1]);
            var seconds = int.Parse(parts[2]);

            return new TimeSpan(
                hours,
                minutes,
                seconds);
        }

        // =========================================================
        // NEXT DEPARTURES
        // =========================================================

        public List<BusDeparture> GetNextDepartures(
            string stopId,
            int count = 5)
        {
            var now = DateTime.Now.TimeOfDay;

            var departures = StopTimes
                .Where(st =>
                    st.StopId == stopId &&
                    st.DepartureTime >= now)

                .Select(st =>
                {
                    if (!_tripsById.TryGetValue(
                            st.TripId,
                            out var trip))
                    {
                        return null;
                    }

                    if (!_routesById.TryGetValue(
                            trip.RouteId,
                            out var route))
                    {
                        return null;
                    }

                    var minutesUntil =
                        (int)Math.Ceiling(
                            (st.DepartureTime - now)
                            .TotalMinutes);

                    return new BusDeparture
                    {
                        Line = route.ShortName,

                        Destination =
                            trip.HeadSign,

                        DepartureTime =
                            st.DepartureTime,

                        MinutesUntilDeparture =
                            minutesUntil
                    };
                })

                .Where(x => x != null)
                .Cast<BusDeparture>()

                .GroupBy(x => new
                {
                    x.Line,
                    x.Destination,
                    x.DepartureTime
                })

                .Select(g => g.First())

                .OrderBy(x => x.DepartureTime)

                .Take(count)

                .ToList();

            return departures;
        }

        // =========================================================
        // DIRECT BUS CONNECTIONS
        // =========================================================

        public List<(
    BusTrip Trip,
    BusRoute Route,
    TripStop FromStop,
    TripStop ToStop)>
    FindDirectConnections(
        List<string> fromStopIds,
        List<string> toStopIds)
        {
            var fromStops = new HashSet<string>(fromStopIds);
            var toStops = new HashSet<string>(toStopIds);

            var connections =
                StopTimes
                    .Where(st => fromStops.Contains(st.StopId))
                    .SelectMany(fromStop =>
                    {
                        var laterStops = StopTimes
                            .Where(st =>
                                st.TripId == fromStop.TripId &&
                                st.StopSequence > fromStop.StopSequence &&
                                toStops.Contains(st.StopId))
                            .OrderBy(st => st.StopSequence)
                            .ToList();

                        if (!laterStops.Any())
                            return Enumerable.Empty<(
                                BusTrip Trip,
                                BusRoute Route,
                                TripStop FromStop,
                                TripStop ToStop)>();

                        var toStop = laterStops.First();

                        if (!_tripsById.TryGetValue(
                                fromStop.TripId,
                                out var trip))
                        {
                            return Enumerable.Empty<(
                                BusTrip Trip,
                                BusRoute Route,
                                TripStop FromStop,
                                TripStop ToStop)>();
                        }

                        if (!_routesById.TryGetValue(
                                trip.RouteId,
                                out var route))
                        {
                            return Enumerable.Empty<(
                                BusTrip Trip,
                                BusRoute Route,
                                TripStop FromStop,
                                TripStop ToStop)>();
                        }

                        return new[]
                        {
                    (
                        Trip: trip,
                        Route: route,
                        FromStop: fromStop,
                        ToStop: toStop
                    )
                        };
                    })
                    .OrderBy(x => x.FromStop.DepartureTime)
                    .ToList();

            return connections;
        }

        // =========================================================
        // DEBUG
        // =========================================================

        public void DebugStopDepartures(
            string stopId)
        {
            var now =
                DateTime.Now.TimeOfDay;

            Console.WriteLine(
                $"Current time: {now}");

            Console.WriteLine(
                $"Searching departures for stop: {stopId}");

            var departures =
                StopTimes

                    .Where(st =>
                        st.StopId == stopId &&
                        st.DepartureTime >= now)

                    .OrderBy(
                        st => st.DepartureTime)

                    .Take(50)

                    .ToList();

            Console.WriteLine(
                $"Found {departures.Count} departures.");

            foreach (var st in departures)
            {
                if (!_tripsById.TryGetValue(
                        st.TripId,
                        out var trip))
                {
                    Console.WriteLine(
                        $"Trip not found: {st.TripId}");

                    continue;
                }

                if (!_routesById.TryGetValue(
                        trip.RouteId,
                        out var route))
                {
                    Console.WriteLine(
                        $"Route not found: {trip.RouteId}");

                    continue;
                }

                Console.WriteLine(
                    $"STOP={stopId} | " +
                    $"TRIP={trip.TripId} | " +
                    $"ROUTE={route.ShortName} | " +
                    $"HEADSIGN={trip.HeadSign} | " +
                    $"TIME={st.DepartureTime}");
            }
        }
    }
}