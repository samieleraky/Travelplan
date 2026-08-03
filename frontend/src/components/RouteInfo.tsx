import { FaRoute, FaClock, FaBus } from "react-icons/fa6";
import "../styles/RouteInfo.css";

export interface RouteLeg {
  line: string;
  destination: string;
  fromStop: string;
  toStop: string;
  departureTime: string;
  arrivalTime: string;
  durationMinutes: number;
}

type RouteInfoProps = {
  distance: number;
  duration: number;
  legs: RouteLeg[];
};

export default function RouteInfo({
  distance,
  duration,
  legs,
}: RouteInfoProps) {
  const distanceKm = (distance / 1000).toFixed(1);

  const totalMinutes = Math.round(duration / 60);
  const hours = Math.floor(totalMinutes / 60);
  const minutes = totalMinutes % 60;

  const formattedDuration =
    hours > 0
      ? `${hours}h ${minutes}min`
      : `${minutes} min`;

  const formatTime = (time: string) => {
    if (!time) return "";

    // TimeSpan fra ASP.NET kan komme som "20:31:42"
    return time.substring(0, 5);
  };

  return (
    <div className="route-info">

      {/* SUMMARY */}
      <div className="route-summary">

        <div className="route-info-item">
          <FaRoute />

          <div>
            <span>Distance</span>
            <strong>{distanceKm} km</strong>
          </div>
        </div>

        <div className="route-info-item">
          <FaClock />

          <div>
            <span>Travel time</span>
            <strong>{formattedDuration}</strong>
          </div>
        </div>

      </div>


      {/* PUBLIC TRANSPORT LEGS */}
      {legs.length > 0 && (
        <div className="route-legs">

          <h3>Journey</h3>

          {legs.map((leg, index) => (
            <div
              className="route-leg"
              key={`${leg.line}-${index}`}
            >

              <div className="route-leg-icon">
                <FaBus />
              </div>

              <div className="route-leg-content">

                <div className="route-leg-header">

                  <strong className="route-line">
                    {leg.line}
                  </strong>

                  <span className="route-destination">
                    {leg.destination}
                  </span>

                </div>

                <div className="route-stop">
                  {leg.fromStop}
                </div>

                <div className="route-time">
                  {formatTime(leg.departureTime)}
                </div>

                <div className="route-arrow">
                  ↓
                </div>

                <div className="route-stop">
                  {leg.toStop}
                </div>

                <div className="route-time">
                  {formatTime(leg.arrivalTime)}
                </div>

                <div className="route-duration">
                  {leg.durationMinutes} min
                </div>

              </div>

            </div>
          ))}

        </div>
      )}

    </div>
  );
}