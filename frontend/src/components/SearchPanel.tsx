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

import {
  FaLocationDot,
  FaCar,
  FaBicycle,
  FaPersonWalking,
} from "react-icons/fa6";

import { HiOutlineSwitchVertical } from "react-icons/hi";
import { FaClock } from "react-icons/fa";

import "../styles/SearchPanel.css";

import type { Place } from "../types/place";


// ---------------------------------------------------------
// ROUTE TYPES
// ---------------------------------------------------------

export interface RouteLeg {
  line: string;
  destination: string;

  fromStop: string;
  toStop: string;

  departureTime: string;
  arrivalTime: string;

  durationMinutes: number;
}


export interface RouteData {
  distance: number;
  duration: number;

  geometry: [number, number][];

  legs: RouteLeg[];
}


// ---------------------------------------------------------
// PROPS
// ---------------------------------------------------------

type SearchPanelProps = {
  setRoute: (route: RouteData) => void;

  setNearbyStops: (
    stops: NearbyStop[]
  ) => void;
};


// ---------------------------------------------------------
// COMPONENT
// ---------------------------------------------------------

export default function SearchPanel({
  setRoute,
  setNearbyStops,
}: SearchPanelProps) {

  // -------------------------------------------------------
  // INPUT VALUES
  // -------------------------------------------------------

  const [from, setFrom] =
    useState("");

  const [to, setTo] =
    useState("");


  // -------------------------------------------------------
  // SELECTED PLACES
  // -------------------------------------------------------

  const [selectedFrom, setSelectedFrom] =
    useState<Place | null>(null);

  const [selectedTo, setSelectedTo] =
    useState<Place | null>(null);


  // -------------------------------------------------------
  // SUGGESTIONS
  // -------------------------------------------------------

  const [showFromSuggestions, setShowFromSuggestions] =
    useState(false);

  const [showToSuggestions, setShowToSuggestions] =
    useState(false);


  const [filteredFrom, setFilteredFrom] =
    useState<Place[]>([]);

  const [filteredTo, setFilteredTo] =
    useState<Place[]>([]);


  // -------------------------------------------------------
  // TRANSPORT PROFILE
  // -------------------------------------------------------

  const [profile, setProfile] =
    useState<RouteProfile>("driving-car");


  // -------------------------------------------------------
  // FIND ROUTE
  // -------------------------------------------------------

  const handleFindRoute = async () => {

    // Make sure both locations are selected
    if (!selectedFrom || !selectedTo) {

      alert(
        "Please choose both locations."
      );

      return;
    }


    try {

      // ---------------------------------------------------
      // GET ROUTE
      // ---------------------------------------------------

      const route = await getRoute({

        fromLatitude:
          selectedFrom.latitude,

        fromLongitude:
          selectedFrom.longitude,

        toLatitude:
          selectedTo.latitude,

        toLongitude:
          selectedTo.longitude,

        profile: profile,

      });


      console.log(
        "ROUTE:",
        route
      );


      // ---------------------------------------------------
      // SEND ROUTE TO LANDING PAGE
      // ---------------------------------------------------

      setRoute({

        distance:
          route.distance,

        duration:
          route.duration,

        geometry:
          route.geometry,

        // Important:
        // This contains the bus legs / transfers
        legs:
          route.legs ?? [],

      });


      // ---------------------------------------------------
      // GET NEARBY BUS STOPS
      // ---------------------------------------------------

      const stops =
        await getNearbyStops(
          selectedFrom.latitude,
          selectedFrom.longitude
        );


      setNearbyStops(
        stops
      );


    } catch (error) {

      console.error(
        "Failed to get route:",
        error
      );

      alert(
        "Could not find route."
      );
    }
  };


  // ---------------------------------------------------------
  // SEARCH FROM LOCATION
  // ---------------------------------------------------------

  const handleFromChange = async (
    value: string
  ) => {

    setFrom(
      value
    );

    // User changed the text,
    // therefore the previous selection is no longer valid.
    setSelectedFrom(
      null
    );


    if (value.length === 0) {

      setFilteredFrom([]);

      setShowFromSuggestions(
        false
      );

      return;
    }


    try {

      const results =
        await searchPlaces(
          value
        );


      setFilteredFrom(
        results
      );

      setShowFromSuggestions(
        true
      );

    } catch (error) {

      console.error(
        "Failed to search places:",
        error
      );
    }
  };


  // ---------------------------------------------------------
  // SEARCH TO LOCATION
  // ---------------------------------------------------------

  const handleToChange = async (
    value: string
  ) => {

    setTo(
      value
    );

    // User changed the text,
    // therefore the previous selection is no longer valid.
    setSelectedTo(
      null
    );


    if (value.length === 0) {

      setFilteredTo([]);

      setShowToSuggestions(
        false
      );

      return;
    }


    try {

      const results =
        await searchPlaces(
          value
        );


      setFilteredTo(
        results
      );

      setShowToSuggestions(
        true
      );

    } catch (error) {

      console.error(
        "Failed to search places:",
        error
      );
    }
  };


  // ---------------------------------------------------------
  // SWAP FROM / TO
  // ---------------------------------------------------------

  const handleSwap = () => {

    // Swap text
    const tempText =
      from;

    setFrom(
      to
    );

    setTo(
      tempText
    );


    // Swap selected places
    const tempPlace =
      selectedFrom;

    setSelectedFrom(
      selectedTo
    );

    setSelectedTo(
      tempPlace
    );


    // Hide suggestions
    setShowFromSuggestions(
      false
    );

    setShowToSuggestions(
      false
    );
  };


  // ---------------------------------------------------------
  // RENDER
  // ---------------------------------------------------------

  return (

    <div className="search-panel">

      <h1>
        Hi, Where do you want to go?
      </h1>


      {/* =====================================================
          FROM
          ===================================================== */}

      <div className="input-group">

        <label>
          From
        </label>


        <div className="input-wrapper">

          <FaLocationDot />


          <input
            type="text"
            placeholder="Start"
            value={from}
            onChange={(e) =>
              handleFromChange(
                e.target.value
              )
            }
          />

        </div>


        {showFromSuggestions &&
          filteredFrom.length > 0 && (

            <div className="suggestions">

              {filteredFrom.map(
                (place) => (

                  <div
                    key={`${place.name}-${place.latitude}-${place.longitude}`}
                    className="suggestion"

                    onClick={() => {

                      setFrom(
                        place.name
                      );

                      setSelectedFrom(
                        place
                      );

                      setShowFromSuggestions(
                        false
                      );

                    }}
                  >

                    {place.name}

                  </div>

                )
              )}

            </div>

          )}

      </div>


      {/* =====================================================
          SWAP
          ===================================================== */}

      <button
        className="swap-button"
        onClick={handleSwap}
        type="button"
      >

        <HiOutlineSwitchVertical />

      </button>


      {/* =====================================================
          TO
          ===================================================== */}

      <div className="input-group">

        <label>
          To
        </label>


        <div className="input-wrapper">

          <FaLocationDot />


          <input
            type="text"
            placeholder="Destination"
            value={to}
            onChange={(e) =>
              handleToChange(
                e.target.value
              )
            }
          />

        </div>


        {showToSuggestions &&
          filteredTo.length > 0 && (

            <div className="suggestions">

              {filteredTo.map(
                (place) => (

                  <div
                    key={`${place.name}-${place.latitude}-${place.longitude}`}
                    className="suggestion"

                    onClick={() => {

                      setTo(
                        place.name
                      );

                      setSelectedTo(
                        place
                      );

                      setShowToSuggestions(
                        false
                      );

                    }}
                  >

                    {place.name}

                  </div>

                )
              )}

            </div>

          )}

      </div>


      {/* =====================================================
          TRANSPORT OPTIONS
          ===================================================== */}

      <div className="transport-options">


        {/* DRIVING */}

        <button
          type="button"

          className={
            profile === "driving-car"
              ? "transport-button active"
              : "transport-button"
          }

          onClick={() =>
            setProfile(
              "driving-car"
            )
          }
        >

          <FaCar />

          <span>
            Driving
          </span>

        </button>


        {/* WALKING */}

        <button
          type="button"

          className={
            profile === "foot-walking"
              ? "transport-button active"
              : "transport-button"
          }

          onClick={() =>
            setProfile(
              "foot-walking"
            )
          }
        >

          <FaPersonWalking />

          <span>
            Walking
          </span>

        </button>


        {/* CYCLING */}

        <button
          type="button"

          className={
            profile === "cycling-regular"
              ? "transport-button active"
              : "transport-button"
          }

          onClick={() =>
            setProfile(
              "cycling-regular"
            )
          }
        >

          <FaBicycle />

          <span>
            Cycling
          </span>

        </button>

      </div>


      {/* =====================================================
          DEPARTURE
          ===================================================== */}

      <button
        className="departure-button"
        type="button"
      >

        <FaClock />

        <span>
          Depart now
        </span>

      </button>


      {/* =====================================================
          FIND ROUTE
          ===================================================== */}

      <button
        className="route-button"
        onClick={handleFindRoute}
        type="button"
      >

        Find Route

      </button>

    </div>

  );
}