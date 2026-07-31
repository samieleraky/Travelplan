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

type RouteMapProps = {
  routeCoordinates: [number, number][];
};

function RouteMap({ routeCoordinates }: RouteMapProps) {
  const map = useMap();

  useEffect(() => {
    if (routeCoordinates.length === 0) return;

    map.fitBounds(routeCoordinates, {
      padding: [50, 50],
    });
  }, [routeCoordinates, map]);

  return null;
}

export default function MapView({
  geometry,
  nearbyStops,
}: MapViewProps) {

  // OpenRouteService sender [lng, lat]
  // Leaflet bruger [lat, lng]

  const routeCoordinates: [number, number][] =
    geometry.map(([lng, lat]) => [lat, lng]);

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

        {/* ROUTE */}
        {routeCoordinates.length > 0 && (
          <>
            <Polyline
              positions={routeCoordinates}
            />

            {/* START */}
            <Marker
              position={routeCoordinates[0]}
            >
              <Popup>
                Start
              </Popup>
            </Marker>

            {/* DESTINATION */}
            <Marker
              position={
                routeCoordinates[
                  routeCoordinates.length - 1
                ]
              }
            >
              <Popup>
                Destination
              </Popup>
            </Marker>
          </>
        )}

        {/* NEARBY BUS STOPS */}
        {nearbyStops.map((stop) => (
          <Marker
            key={stop.stopId}
            position={[
              stop.latitude,
              stop.longitude,
            ]}
          >
            <Popup>

              <strong>
                {stop.name}
              </strong>

              <br />

              {Math.round(stop.distance)} m

              <hr />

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