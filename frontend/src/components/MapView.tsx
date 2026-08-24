import {
  MapContainer,
  TileLayer,
  Polyline,
  Marker,
  CircleMarker,
  Popup,
  Tooltip,
  useMap,
} from "react-leaflet";

import { useEffect } from "react";
import { FaPersonWalking } from "react-icons/fa6";
import type { NearbyStop } from "../services/gtfsService";
import type { RouteLeg, StopMarker } from "../services/routeService";
import BusStopPopup from "./BusStopPopup";
import { getLineColor } from "../utils/lineColor";

import "../styles/MapView.css";

// Matcher farverne i tokens.css (Leaflet kan ikke læse CSS custom properties)
const COLOR_TRAM = "#00a896";
const COLOR_WALK = "#6b7686";
const COLOR_WALK_PRIMARY = "#1a1f29"; // massiv mørk linje til en hel gåtur

function formatWalkDuration(minutes: number) {
  const hours = Math.floor(minutes / 60);
  const mins = minutes % 60;
  return hours > 0 ? `${hours}t ${mins}min` : `${mins} min`;
}

// Mellemstop mærket med hvilket transportmiddel de sidder på, så prikken
// på kortet kan få samme farve som selve ruten (tram = turkis, bus = blå).
export type RouteStopMarker = StopMarker & { isTram?: boolean; line?: string };

type MapViewProps = {
  geometry: [number, number][];
  legs?: RouteLeg[]; // ny — bruges til at style hvert ben (gang/bus/tram) hver for sig
  nearbyStops: NearbyStop[];
  busStops?: RouteStopMarker[]; // ny — mellemstop for den valgte rejse
};

function RouteMap({
  routeCoordinates,
}: {
  routeCoordinates: [number, number][];
}) {
  const map = useMap();

  useEffect(() => {
    if (routeCoordinates.length < 2) {
      return;
    }

    map.fitBounds(routeCoordinates, {
      padding: [80, 80],
    });
  }, [routeCoordinates, map]);

  return null;
}

export default function MapView({
  geometry,
  legs = [],
  nearbyStops,
  busStops = [],
}: MapViewProps) {

  const routeCoordinates: [number, number][] =
    geometry.map(([longitude, latitude]) => [
      latitude,
      longitude,
    ]);

  const legCoordinateSets = legs
    .map((leg) => ({
      leg,
      coordinates: leg.geometry.map(
        ([longitude, latitude]): [number, number] => [latitude, longitude]
      ),
    }))
    .filter((entry) => entry.coordinates.length >= 2);

  // Hele ruten er ét gangben (ikke bare et tilslutningsben til en bus/tram) —
  // giv den sin egen tydelige stil i stedet for den diskrete stiplede linje.
  const isWalkOnlyRoute = legs.length === 1 && legs[0].type === "walk";

  return (
    <div className="map-wrapper">

      <MapContainer
        center={[28.2916, -16.6291]}
        zoom={11}
        scrollWheelZoom={true}
        className="map-container"
      >

        <TileLayer
          attribution="© OpenStreetMap contributors"
          url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
        />

        <RouteMap
          routeCoordinates={routeCoordinates}
        />

        {/* =========================
            GANGTID-LABEL (ren gåtur)
        ========================= */}

        {isWalkOnlyRoute && routeCoordinates.length > 0 && (
          <Marker position={routeCoordinates[0]} opacity={0}>
            <Tooltip
              permanent
              direction="right"
              offset={[10, 0]}
              className="walk-duration-label"
            >
              <FaPersonWalking /> {formatWalkDuration(legs[0].durationMinutes)}
            </Tooltip>
          </Marker>
        )}

        {/* =========================
            ROUTE
        ========================= */}

        {legCoordinateSets.length > 0
          ? legCoordinateSets.map(({ leg, coordinates }, index) => {
              const isWalk = leg.type === "walk";
              const isTram = leg.type === "bus" && leg.routeType === 0;

              return (
                <Polyline
                  key={index}
                  positions={coordinates}
                  pathOptions={
                    isWalk
                      ? isWalkOnlyRoute
                        ? { color: COLOR_WALK_PRIMARY, weight: 5 }
                        : {
                            color: COLOR_WALK,
                            weight: 4,
                            dashArray: "1, 10",
                            lineCap: "round",
                          }
                      : {
                          color: isTram ? COLOR_TRAM : getLineColor(leg.line),
                          weight: 6,
                        }
                  }
                />
              );
            })
          : routeCoordinates.length >= 2 && (
              <Polyline
                positions={routeCoordinates}
                pathOptions={{
                  weight: 6,
                }}
              />
            )}

        {routeCoordinates.length >= 2 && (
          <>
            <Marker
              position={routeCoordinates[0]}
            >
              <Popup>
                <strong>Start</strong>
              </Popup>
            </Marker>

            <Marker
              position={
                routeCoordinates[
                  routeCoordinates.length - 1
                ]
              }
            >
              <Popup>
                <strong>Destination</strong>
              </Popup>
            </Marker>
          </>
        )}

        {/* =========================
            BUS-STOP MARKØRER LANGS RUTEN
        ========================= */}

        {busStops.map((stop) => (
          <CircleMarker
            key={stop.stopId}
            center={[stop.latitude, stop.longitude]}
            radius={5}
            pathOptions={{
              color: stop.isTram ? COLOR_TRAM : getLineColor(stop.line),
              weight: 2,
              fillColor: "#ffffff",
              fillOpacity: 1,
            }}
          >
            <Popup>
              {stop.name}
            </Popup>
          </CircleMarker>
        ))}

        {/* =========================
            NEARBY BUS STOPS
        ========================= */}

        {nearbyStops.map((stop) => (
          <Marker
            key={stop.stopId}
            position={[
              stop.latitude,
              stop.longitude,
            ]}
          >
            <Popup
              maxWidth={380}
              minWidth={320}
            >
              <BusStopPopup
                stopId={stop.stopId}
              />
            </Popup>
          </Marker>
        ))}

      </MapContainer>

    </div>
  );
}