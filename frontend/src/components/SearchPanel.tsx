import { useState } from "react";
import { searchPlaces } from "../services/placeService";
import {
  getRoute,
  type RouteProfile,
} from "../services/routeService";

import {
  getNearbyStops,
  type NearbyStop,
} from "../services/gtfsService";

import { FaLocationDot, FaCar, FaBicycle, FaPersonWalking } from "react-icons/fa6";
import { HiOutlineSwitchVertical } from "react-icons/hi";
import { FaClock } from "react-icons/fa";

import "../styles/SearchPanel.css";
import type { Place } from "../types/place";

export interface RouteData {
  distance: number;
  duration: number;
  geometry: [number, number][];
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

  const [selectedFrom, setSelectedFrom] =
    useState<Place | null>(null);

  const [selectedTo, setSelectedTo] =
    useState<Place | null>(null);

  const [showFromSuggestions, setShowFromSuggestions] =
    useState(false);

  const [showToSuggestions, setShowToSuggestions] =
    useState(false);

  const [filteredFrom, setFilteredFrom] =
    useState<Place[]>([]);

  const [filteredTo, setFilteredTo] =
    useState<Place[]>([]);

  // Valgt transportform
  const [profile, setProfile] =
    useState<RouteProfile>("driving-car");

  // Hent rute
  const handleFindRoute = async () => {
    if (!selectedFrom || !selectedTo) {
      alert("Please choose both locations.");
      return;
    }

    try {
      const route = await getRoute({
        fromLatitude: selectedFrom.latitude,
        fromLongitude: selectedFrom.longitude,

        toLatitude: selectedTo.latitude,
        toLongitude: selectedTo.longitude,

        // Bruger den transportform brugeren har valgt
        profile: profile,
      });

      console.log("ROUTE:", route);

      // Sender hele ruten til LandingPage
      setRoute({
        distance: route.distance,
        duration: route.duration,
        geometry: route.geometry,
      });
const stops = await getNearbyStops(
  selectedFrom.latitude,
  selectedFrom.longitude
);

setNearbyStops(stops);


    } catch (error) {
      console.error("Failed to get route:", error);
      alert("Could not find route.");
    }
  };

  return (
    <div className="search-panel">

      <h1>Hi, Where do you want to go?</h1>

      {/* FROM */}
      <div className="input-group">
        <label>From</label>

        <div className="input-wrapper">
          <FaLocationDot />

          <input
            type="text"
            placeholder="Start"
            value={from}
            onChange={async (e) => {
              const value = e.target.value;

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
                console.error(
                  "Failed to search places:",
                  error
                );
              }
            }}
          />
        </div>

        {showFromSuggestions &&
          filteredFrom.length > 0 && (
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

      {/* SWAP */}
      <button
        className="swap-button"
        onClick={() => {
          const tempText = from;

          setFrom(to);
          setTo(tempText);

          const tempPlace = selectedFrom;

          setSelectedFrom(selectedTo);
          setSelectedTo(tempPlace);
        }}
      >
        <HiOutlineSwitchVertical />
      </button>

      {/* TO */}
      <div className="input-group">
        <label>To</label>

        <div className="input-wrapper">
          <FaLocationDot />

          <input
            type="text"
            placeholder="Destination"
            value={to}

            onChange={async (e) => {
              const value = e.target.value;

              setTo(value);
              setSelectedTo(null);

              if (value.length === 0) {
                setFilteredTo([]);
                setShowToSuggestions(false);
                return;
              }

              try {
                const results =
                  await searchPlaces(value);

                setFilteredTo(results);
                setShowToSuggestions(true);

              } catch (error) {
                console.error(
                  "Failed to search places:",
                  error
                );
              }
            }}
          />
        </div>

        {showToSuggestions &&
          filteredTo.length > 0 && (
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

      {/* TRANSPORT OPTIONS */}
      <div className="transport-options">

        <button
          type="button"
          className={
            profile === "driving-car"
              ? "transport-button active"
              : "transport-button"
          }
          onClick={() => {
            setProfile("driving-car");
          }}
        >
          <FaCar />
          <span>Driving</span>
        </button>

        <button
          type="button"
          className={
            profile === "foot-walking"
              ? "transport-button active"
              : "transport-button"
          }
          onClick={() => {
            setProfile("foot-walking");
          }}
        >
          <FaPersonWalking />
          <span>Walking</span>
        </button>

        <button
          type="button"
          className={
            profile === "cycling-regular"
              ? "transport-button active"
              : "transport-button"
          }
          onClick={() => {
            setProfile("cycling-regular");
          }}
        >
          <FaBicycle />
          <span>Cycling</span>
        </button>

      </div>

      {/* DEPARTURE */}
      <button className="departure-button">
        <FaClock />
        <span>Depart now</span>
      </button>

      {/* FIND ROUTE */}
      <button
        className="route-button"
        onClick={handleFindRoute}
      >
        Find Route
      </button>

    </div>
  );
}