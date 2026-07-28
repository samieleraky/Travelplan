import { FaRoute, FaClock } from "react-icons/fa6";
import "../styles/RouteInfo.css";

type RouteInfoProps = {
  distance: number;
  duration: number;
};

export default function RouteInfo({
  distance,
  duration,
}: RouteInfoProps) {
  const distanceKm = (distance / 1000).toFixed(1);

  const totalMinutes = Math.round(duration / 60);
  const hours = Math.floor(totalMinutes / 60);
  const minutes = totalMinutes % 60;

  const formattedDuration =
    hours > 0
      ? `${hours}h ${minutes}min`
      : `${minutes} min`;

  return (
    <div className="route-info">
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
  );
}