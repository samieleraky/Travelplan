import { FaBus, FaTrain, FaClock, FaArrowRight, FaPersonWalking } from "react-icons/fa6";
import type { TripOption } from "../services/routeService";
import { getLineColor } from "../utils/lineColor";
import "../styles/RouteInfo.css";

type RouteInfoProps = {
  options: TripOption[];
  selectedIndex: number;
  onSelect: (index: number) => void;
};

function formatTime(time?: string) {
  if (!time) return "";
  return time.substring(0, 5);
}

function formatDuration(seconds: number) {
  const totalMinutes = Math.round(seconds / 60);
  const hours = Math.floor(totalMinutes / 60);
  const minutes = totalMinutes % 60;
  return hours > 0 ? `${hours}h ${minutes}min` : `${minutes} min`;
}

function isTram(leg: { type: string; routeType?: number }) {
  return leg.type === "bus" && leg.routeType === 0;
}

export default function RouteInfo({
  options,
  selectedIndex,
  onSelect,
}: RouteInfoProps) {

  if (!options || options.length === 0) return null;

  const selected = options[selectedIndex];
  if (!selected) return null;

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

                  {leg.type === "walk" ? (
                    <span className="trip-option-walk-badge">
                      <FaPersonWalking /> {leg.durationMinutes} min
                    </span>
                  ) : isTram(leg) ? (
                    <span className="trip-option-tram-badge">
                      <FaTrain /> {leg.line}
                    </span>
                  ) : (
                    <span
                      className="trip-option-line-badge"
                      style={{
                        background: `${getLineColor(leg.line)}1a`,
                        color: getLineColor(leg.line),
                      }}
                    >
                      <FaBus /> {leg.line}
                    </span>
                  )}
                </span>
              ))}
            </div>

            {option.transferCount > 0 && (
              <span className="trip-option-transfers">
                {option.transferCount} transfer{option.transferCount > 1 ? "s" : ""}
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
              <div
                className={
                  leg.type === "walk"
                    ? "route-leg route-leg-walk"
                    : isTram(leg)
                    ? "route-leg route-leg-tram"
                    : "route-leg"
                }
                key={`${leg.line ?? "walk"}-${index}`}
              >
                <div
                  className="route-leg-icon"
                  style={
                    leg.type !== "walk" && !isTram(leg)
                      ? {
                          background: `${getLineColor(leg.line)}1a`,
                          color: getLineColor(leg.line),
                        }
                      : undefined
                  }
                >
                  {leg.type === "walk" ? (
                    <FaPersonWalking />
                  ) : isTram(leg) ? (
                    <FaTrain />
                  ) : (
                    <FaBus />
                  )}
                </div>

                <div className="route-leg-content">

                  {leg.type === "walk" ? (
                    <div className="route-leg-header">
                      <strong className="route-line">Walk</strong>
                      <span className="route-destination">
                        {leg.durationMinutes} min
                        {leg.walkDistanceMeters ? ` (${Math.round(leg.walkDistanceMeters)} m)` : ""}
                      </span>
                    </div>
                  ) : (
                    <div className="route-leg-header">
                      <strong className="route-line">{leg.line}</strong>
                      <span className="route-destination">{leg.destination}</span>
                    </div>
                  )}

                  <div className="route-stop">{leg.fromStop}</div>
                  {leg.type !== "walk" && (
                    <div className="route-time">{formatTime(leg.departureTime)}</div>
                  )}

                  <div className="route-arrow">↓</div>

                  <div className="route-stop">{leg.toStop}</div>
                  {leg.type !== "walk" && (
                    <div className="route-time">{formatTime(leg.arrivalTime)}</div>
                  )}

                  {leg.type === "bus" && (
                    <div className="route-duration">{leg.durationMinutes} min</div>
                  )}
                </div>
              </div>
            ))}
          </div>

        </div>
      )}

    </div>
  );
}