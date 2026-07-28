import {
  MapContainer,
  TileLayer,
  Polyline,
  Marker,
  Popup,
  useMap,
} from "react-leaflet";

import { useEffect } from "react";
import "../styles/MapView.css";

type MapViewProps = {
  geometry: [number, number][];
};

type RouteMapProps = {
  routeCoordinates: [number, number][];
};

function RouteMap({ routeCoordinates }: RouteMapProps) {
  const map = useMap();

  useEffect(() => {
    if (routeCoordinates.length === 0) {
      return;
    }

    const bounds = routeCoordinates.map(
      ([latitude, longitude]) => [latitude, longitude] as [number, number]
    );

    map.fitBounds(bounds, {
      padding: [50, 50],
    });
  }, [routeCoordinates, map]);

  return null;
}

export default function MapView({ geometry }: MapViewProps) {
  // OpenRouteService:
  // [longitude, latitude]

  // Leaflet:
  // [latitude, longitude]

  const routeCoordinates: [number, number][] = geometry.map(
    ([longitude, latitude]) => [latitude, longitude]
  );

  return (
    <div className="map-wrapper">
      <MapContainer
        center={[28.2916, -16.6291]}
        zoom={11}
        scrollWheelZoom={true}
        className="map-container"
      >
        <TileLayer
          attribution="&copy; OpenStreetMap contributors"
          url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
        />

        {/* Flytter/zoomer kortet til den nye rute */}
        <RouteMap routeCoordinates={routeCoordinates} />

        {/* Selve ruten */}
        {routeCoordinates.length > 0 && (
          <>
            <Polyline positions={routeCoordinates} />

            {/* Start */}
            <Marker position={routeCoordinates[0]}>
              <Popup>Start</Popup>
            </Marker>

            {/* Destination */}
            <Marker
              position={routeCoordinates[routeCoordinates.length - 1]}
            >
              <Popup>Destination</Popup>
            </Marker>
          </>
        )}
      </MapContainer>
    </div>
  );
}