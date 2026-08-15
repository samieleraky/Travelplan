import {
  MapContainer,
  TileLayer,
  Polyline,
  Marker,
  CircleMarker,
  Popup,
  useMap,
} from "react-leaflet";

import { useEffect } from "react";
import type { NearbyStop } from "../services/gtfsService";
import type { StopMarker } from "../services/routeService";
import BusStopPopup from "./BusStopPopup";

import "../styles/MapView.css";

type MapViewProps = {
  geometry: [number, number][];
  nearbyStops: NearbyStop[];
  busStops?: StopMarker[]; // ny — mellemstop for den valgte rejse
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
  nearbyStops,
  busStops = [],
}: MapViewProps) {

  const routeCoordinates: [number, number][] =
    geometry.map(([longitude, latitude]) => [
      latitude,
      longitude,
    ]);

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
            ROUTE
        ========================= */}

        {routeCoordinates.length >= 2 && (
          <>
            <Polyline
              positions={routeCoordinates}
              pathOptions={{
                weight: 6,
              }}
            />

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
              color: "#2F6BFF",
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