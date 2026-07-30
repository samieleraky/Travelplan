using System.Globalization;
using Backend.Models;

namespace Backend.Services
{
    public class GTFSService
    {
        public List<BusStop> Stops { get; } = new();

        public List<TripStop> StopTimes { get; } = new();

        public GTFSService()
        {
            LoadStops();
            LoadStopTimes();
        }

        private void LoadStops()
        {
            var path = Path.Combine(
                AppContext.BaseDirectory,
                "GTFS",
                "stops.txt");

            var lines = File.ReadAllLines(path);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var cols = line.Split(',');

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

        private void LoadStopTimes()
        {
            var path = Path.Combine(
                AppContext.BaseDirectory,
                "GTFS",
                "stop_times.txt");

            var lines = File.ReadAllLines(path);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var cols = line.Split(',');

                StopTimes.Add(new TripStop
                {
                    TripId = cols[0],
                    ArrivalTime = ParseGtfsTime(cols[1]),
                    DepartureTime = ParseGtfsTime(cols[2]),
                    StopId = cols[3],
                    StopSequence = int.Parse(cols[4])
                });

            }
        }
        private TimeSpan ParseGtfsTime(string time)
        {
            var parts = time.Split(':');

            int hours = int.Parse(parts[0]);
            int minutes = int.Parse(parts[1]);
            int seconds = int.Parse(parts[2]);

            return new TimeSpan(hours, minutes, seconds);
        }
    }
}