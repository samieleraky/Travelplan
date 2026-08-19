import { useState } from "react";

import { searchPlaces } from "../services/placeService";

import {
  getRoute,
  type RouteProfile,
  type RouteLeg,
  type TripOption,
} from "../services/routeService";

import {
  getNearbyStops,
  type NearbyStop,
} from "../services/gtfsService";

import {
  FaLocationDot,
  FaBus,
  FaLocationCrosshairs, 
  FaPersonWalking,
} from "react-icons/fa6";

import { HiOutlineSwitchVertical } from "react-icons/hi";
import { FaClock } from "react-icons/fa";

import "../styles/SearchPanel.css";

import type { Place } from "../types/place";


export interface RouteData {
  distance: number;
  duration: number;
  geometry: [number, number][];
  legs: RouteLeg[];
  options: TripOption[];
}


type SearchPanelProps = {
  setRoute: (route: RouteData) => void;
  setNearbyStops: (stops: NearbyStop[]) => void;
};


export default function SearchPanel({
  setRoute,
  setNearbyStops,
}: SearchPanelProps) {

  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");

  const [selectedFrom, setSelectedFrom] = useState<Place | null>(null);
  const [selectedTo, setSelectedTo] = useState<Place | null>(null);

  const [showFromSuggestions, setShowFromSuggestions] = useState(false);
  const [showToSuggestions, setShowToSuggestions] = useState(false);

  const [filteredFrom, setFilteredFrom] = useState<Place[]>([]);
  const [filteredTo, setFilteredTo] = useState<Place[]>([]);

  const [profile, setProfile] = useState<RouteProfile>("transit");


  const [isSearching, setIsSearching] = useState(false);
const [searchError, setSearchError] = useState<string | null>(null);

const [locating, setLocating] = useState(false);
const [locationError, setLocationError] = useState<string | null>(null);

  // -------------------------------------------------------
  // AFGANGSTIDSPUNKT
  // -------------------------------------------------------

  const [departureMode, setDepartureMode] =
    useState<"now" | "custom">("now");

  const [departureDateTime, setDepartureDateTime] =
    useState<string>("");

  const [showDeparturePicker, setShowDeparturePicker] =
    useState(false);


 const handleFindRoute = async () => {
  if (!selectedFrom || !selectedTo) {
    alert("Vælg venligst både fra- og tilsted.");
    return;
  }

  setIsSearching(true);
  setSearchError(null);

  try {
    const route = await getRoute({
      fromLatitude: selectedFrom.latitude,
      fromLongitude: selectedFrom.longitude,
      toLatitude: selectedTo.latitude,
      toLongitude: selectedTo.longitude,
      profile: profile,
      departureDateTime:
        departureMode === "custom" && departureDateTime
          ? departureDateTime
          : undefined,
    });

    console.log("ROUTE:", route);

    if (!route.options || route.options.length === 0) {
      setSearchError("Ingen rute fundet. Prøv et andet tidspunkt eller sted.");
      setRoute({
        distance: 0,
        duration: 0,
        geometry: [],
        legs: [],
        options: [],
      });
      return;
    }

    setRoute({
      distance: route.distance,
      duration: route.duration,
      geometry: route.geometry,
      legs: route.legs ?? [],
      options: route.options,
    });

    const stops = await getNearbyStops(
      selectedFrom.latitude,
      selectedFrom.longitude
    );

    setNearbyStops(stops);

  } catch (error) {
    console.error("Failed to get route:", error);
    setSearchError("Der opstod en fejl. Tjek din forbindelse og prøv igen.");
  } finally {
    setIsSearching(false);
  }
};


  const handleFromChange = async (value: string) => {
    setFrom(value);
    setSelectedFrom(null);

    if (value.length === 0) {
      setFilteredFrom([]);
      setShowFromSuggestions(false);
      return;
    }

    try {
      const results = await searchPlaces(value);
      setFilteredFrom(results);
      setShowFromSuggestions(true);
    } catch (error) {
      console.error("Failed to search places:", error);
    }
  };


  const handleToChange = async (value: string) => {
    setTo(value);
    setSelectedTo(null);

    if (value.length === 0) {
      setFilteredTo([]);
      setShowToSuggestions(false);
      return;
    }

    try {
      const results = await searchPlaces(value);
      setFilteredTo(results);
      setShowToSuggestions(true);
    } catch (error) {
      console.error("Failed to search places:", error);
    }
  };


  const handleSwap = () => {
    const tempText = from;
    setFrom(to);
    setTo(tempText);

    const tempPlace = selectedFrom;
    setSelectedFrom(selectedTo);
    setSelectedTo(tempPlace);

    setShowFromSuggestions(false);
    setShowToSuggestions(false);
  };

//Handle location of user 
  const handleUseMyLocation = () => {
  if (!("geolocation" in navigator)) {
    setLocationError("Din browser understøtter ikke lokalisering.");
    return;
  }

  setLocating(true);
  setLocationError(null);

  navigator.geolocation.getCurrentPosition(
    (position) => {
      setFrom("Din placering");
      setSelectedFrom({
        name: "Din placering",
        latitude: position.coords.latitude,
        longitude: position.coords.longitude,
      });
      setShowFromSuggestions(false);
      setLocating(false);
    },
    () => {
      setLocationError("Kunne ikke finde din placering. Tillad adgang til lokalisering.");
      setLocating(false);
    },
    { enableHighAccuracy: true, timeout: 10000 }
  );
};

  // -------------------------------------------------------
  // FORMATTER TIL VISNING PÅ KNAPPEN
  // -------------------------------------------------------

  const departureLabel = (() => {
    if (departureMode === "now" || !departureDateTime) {
      return "Afgang nu";
    }

    const date = new Date(departureDateTime);

    return date.toLocaleString(undefined, {
      weekday: "short",
      hour: "2-digit",
      minute: "2-digit",
    });
  })();


  return (
    <div className="search-panel">

      <h1>Hvor skal du hen?</h1>

      <div className="input-group">
        <label>Fra</label>

        <div className="input-wrapper">
          <FaLocationDot />
          <input
            type="text"
            placeholder="Startsted"
            value={from}
            onChange={(e) => handleFromChange(e.target.value)}
          />
          <button
            type="button"
            className="locate-button"
            onClick={handleUseMyLocation}
            disabled={locating}
            title="Brug min placering"
          >
            {locating ? <span className="route-button-spinner" /> : <FaLocationCrosshairs />}
          </button>
        </div>

        {locationError && <div className="search-error">{locationError}</div>}

        {showFromSuggestions && filteredFrom.length > 0 && (
          <div className="suggestions">
            {filteredFrom.map((place) => (
              <div
                key={`${place.name}-${place.latitude}-${place.longitude}`}
                className="suggestion"
                onClick={() => {
                  setFrom(place.name);
                  setSelectedFrom(place);
                  setShowFromSuggestions(false);
                }}
              >
                {place.name}
              </div>
            ))}
          </div>
        )}
      </div>

      <button className="swap-button" onClick={handleSwap} type="button">
        <HiOutlineSwitchVertical />
      </button>

      <div className="input-group">
        <label>Til</label>

        <div className="input-wrapper">
          <FaLocationDot />
          <input
            type="text"
            placeholder="Destination"
            value={to}
            onChange={(e) => handleToChange(e.target.value)}
          />
        </div>

        {showToSuggestions && filteredTo.length > 0 && (
          <div className="suggestions">
            {filteredTo.map((place) => (
              <div
                key={`${place.name}-${place.latitude}-${place.longitude}`}
                className="suggestion"
                onClick={() => {
                  setTo(place.name);
                  setSelectedTo(place);
                  setShowToSuggestions(false);
                }}
              >
                {place.name}
              </div>
            ))}
          </div>
        )}
      </div>

      <div className="transport-options">
  <button
    type="button"
    className={profile === "transit" ? "transport-button active" : "transport-button"}
    onClick={() => setProfile("transit")}
  >
    <FaBus />
    <span>Offentlig transport</span>
  </button>

  <button
    type="button"
    className={profile === "foot-walking" ? "transport-button active" : "transport-button"}
    onClick={() => setProfile("foot-walking")}
  >
    <FaPersonWalking />
    <span>Gang</span>
  </button>
</div>


      {/* =====================================================
          AFGANGSTIDSPUNKT
          ===================================================== */}

      <div className="departure-section">

        <button
          className="departure-button"
          type="button"
          onClick={() => setShowDeparturePicker(!showDeparturePicker)}
        >
          <FaClock />
          <span>{departureLabel}</span>
        </button>

        {showDeparturePicker && (
          <div className="departure-picker">

            <div className="departure-picker-options">

              <button
                type="button"
                className={
                  departureMode === "now"
                    ? "departure-option active"
                    : "departure-option"
                }
                onClick={() => {
                  setDepartureMode("now");
                  setShowDeparturePicker(false);
                }}
              >
                Afgang nu
              </button>

              <button
                type="button"
                className={
                  departureMode === "custom"
                    ? "departure-option active"
                    : "departure-option"
                }
                onClick={() => setDepartureMode("custom")}
              >
                Vælg tidspunkt
              </button>

            </div>

            {departureMode === "custom" && (
              <input
                type="datetime-local"
                className="departure-datetime-input"
                value={departureDateTime}
                onChange={(e) => setDepartureDateTime(e.target.value)}
              />
            )}

            {departureMode === "custom" && (
              <button
                type="button"
                className="departure-confirm-button"
                onClick={() => setShowDeparturePicker(false)}
              >
                OK
              </button>
            )}

          </div>
        )}

      </div>


      <button
  className="route-button"
  onClick={handleFindRoute}
  type="button"
  disabled={isSearching}
>
  {isSearching ? (
    <span className="route-button-spinner" />
  ) : (
    "Find rejse"
  )}
</button>

{searchError && (
  <div className="search-error">
    {searchError}
  </div>
)}

</div>
  );
}