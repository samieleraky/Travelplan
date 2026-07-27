import { useState } from "react";
import { searchPlaces } from "../services/placeService";
import { FaLocationDot } from "react-icons/fa6";
import { HiOutlineSwitchVertical } from "react-icons/hi";
import { FaClock } from "react-icons/fa";
import "../styles/SearchPanel.css";
import type {Place} from "../types/place";

export default function SearchPanel() {
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");

  const [showFromSuggestions, setShowFromSuggestions] = useState(false);
  const [showToSuggestions, setShowToSuggestions] = useState(false);

  const [filteredFrom, setFilteredFrom] = useState<Place[]>([]);
const [filteredTo, setFilteredTo] = useState<Place[]>([]);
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

              if (value.length === 0) {
                setFilteredFrom([]);
                setShowFromSuggestions(false);
                return;
              }

              const results = await searchPlaces(value);

              setFilteredFrom(results);
              setShowFromSuggestions(true);
            }}
          />
        </div>

        {showFromSuggestions && filteredFrom.length > 0 && (
          <div className="suggestions">
            {filteredFrom.map((place) => (
              <div
                key={place.name}
                className="suggestion"
                onClick={() => {
                  setFrom(place.name);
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
          const temp = from;
          setFrom(to);
          setTo(temp);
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

              if (value.length === 0) {
                setFilteredTo([]);
                setShowToSuggestions(false);
                return;
              }

              const results = await searchPlaces(value);

              setFilteredTo(results);
              setShowToSuggestions(true);
            }}
          />
        </div>

        {showToSuggestions && filteredTo.length > 0 && (
          <div className="suggestions">
            {filteredTo.map((place) => (
              <div
                key={place.name}
                className="suggestion"
                onClick={() => {
                  setTo(place.name);
                  setShowToSuggestions(false);
                }}
              >
                {place.name}
              </div>
            ))}
          </div>
        )}
      </div>

      <button className="departure-button">
        <FaClock />
        <span>Depart now</span>
      </button>

      <button className="route-button">
        Find Route
      </button>
    </div>
  );
}