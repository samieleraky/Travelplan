import {
  MapContainer,
  TileLayer,
  Polyline,
  Marker,
  Popup,
  useMap,
} from "react-leaflet";

import { useEffect } from "react";
import type { NearbyStop } from "../services/gtfsService";
import BusStopPopup from "./BusStopPopup";

import "../styles/MapView.css";

type MapViewProps = {
  geometry: [number, number][];
  nearbyStops: NearbyStop[];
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
}: MapViewProps) {

  /*
   * OpenRouteService:
   * [longitude, latitude]
   *
   * Leaflet:
   * [latitude, longitude]
   */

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