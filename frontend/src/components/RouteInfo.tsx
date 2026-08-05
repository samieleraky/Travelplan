import { FaBus, FaClock, FaArrowRight } from "react-icons/fa6";
import type { TripOption } from "../services/routeService";
import "../styles/RouteInfo.css";

type RouteInfoProps = {
  options: TripOption[];
  selectedIndex: number;
  onSelect: (index: number) => void;
};

function formatTime(time: string) {
  if (!time) return "";
  return time.substring(0, 5);
}

function formatDuration(seconds: number) {
  const totalMinutes = Math.round(seconds / 60);
  const hours = Math.floor(totalMinutes / 60);
  const minutes = totalMinutes % 60;

  return hours > 0 ? `${hours}h ${minutes}min` : `${minutes} min`;
}

export default function RouteInfo({
  options,
  selectedIndex,
  onSelect,
}: RouteInfoProps) {

   if (!options || options.length === 0) {
    return null;
  }

  const selected = options[selectedIndex];

if (!selected) {
    return null;
  }


  return (
    <div className="route-info">

      {/* LISTE AF REJSEMULIGHEDER */}
      <div className="trip-options-list">
        {options.map((option, index) => (
          <button
            key={index}
            type="button"
            className={
              index === selectedIndex
                ? "trip-option-card selected"
                : "trip-option-card"
            }
            onClick={() => onSelect(index)}
          >
            <div className="trip-option-times">
              <strong>
                {formatTime(option.departureTime)} – {formatTime(option.arrivalTime)}
              </strong>
              <span>{formatDuration(option.durationSeconds)}</span>
            </div>

            <div className="trip-option-legs">
              {option.legs.map((leg, legIndex) => (
                <span className="trip-option-leg" key={legIndex}>
                  {legIndex > 0 && <FaArrowRight className="trip-option-arrow" />}
                  <span className="trip-option-line-badge">
                    <FaBus /> {leg.line}
                  </span>
                </span>
              ))}
            </div>

            {option.transferCount > 0 && (
              <span className="trip-option-transfers">
                {option.transferCount} skift
              </span>
            )}
          </button>
        ))}
      </div>


      {/* DETALJER FOR VALGT REJSE */}
      {selected && (
        <div className="route-details">

          <div className="route-summary">
            <div className="route-info-item">
              <FaClock />
              <div>
                <span>Travel time</span>
                <strong>{formatDuration(selected.durationSeconds)}</strong>
              </div>
            </div>
          </div>

          <div className="route-legs">
            <h3>Journey</h3>

            {selected.legs.map((leg, index) => (
              <div className="route-leg" key={`${leg.line}-${index}`}>
                <div className="route-leg-icon">
                  <FaBus />
                </div>

                <div className="route-leg-content">
                  <div className="route-leg-header">
                    <strong className="route-line">{leg.line}</strong>
                    <span className="route-destination">{leg.destination}</span>
                  </div>

                  <div className="route-stop">{leg.fromStop}</div>
                  <div className="route-time">{formatTime(leg.departureTime)}</div>

                  <div className="route-arrow">↓</div>

                  <div className="route-stop">{leg.toStop}</div>
                  <div className="route-time">{formatTime(leg.arrivalTime)}</div>

                  <div className="route-duration">{leg.durationMinutes} min</div>
                </div>
              </div>
            ))}
          </div>

        </div>
      )}

    </div>
  );
}