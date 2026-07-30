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

  // OpenRouteService sender [lng,lat]
  // Leaflet bruger [lat,lng]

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

        <RouteMap routeCoordinates={routeCoordinates} />

        {routeCoordinates.length > 0 && (
          <>
            <Polyline positions={routeCoordinates} />

            <Marker position={routeCoordinates[0]}>
              <Popup>Start</Popup>
            </Marker>

            <Marker
              position={
                routeCoordinates[
                  routeCoordinates.length - 1
                ]
              }
            >
              <Popup>Destination</Popup>
            </Marker>
          </>
        )}

        {nearbyStops.map((stop) => (
          <Marker
            key={stop.stopId}
            position={[stop.latitude, stop.longitude]}
          >
            <Popup>
              <strong>{stop.name}</strong>
              <br />
              {Math.round(stop.distance)} m
            </Popup>
          </Marker>
        ))}
      </MapContainer>
    </div>
  );
}