import {MapContainer, TileLayer, Marker, Popup} from "react-leaflet";
import "../styles/MapView.css";
export default function MapView() {
return (
    <div className="map-wrapper"> 
      <MapContainer
        center={[28.2916, -16.6291]}
        zoom={11}
        scrollWheelZoom={true}
        className="map-container"
      >
        <TileLayer
          attribution='&copy; OpenStreetMap contributors'
          url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
        />
        <Marker position={[28.4636, -16.2518]}>
          <Popup>Santa Cruz</Popup>
        </Marker>
        <Marker position={[28.1225, -16.7260]}>
          <Popup>Costa Adeje</Popup>
        </Marker>
        <Marker position={[28.0497, -16.7205]}>
          <Popup>Los Cristianos</Popup>
        </Marker>
      </MapContainer>
    </div>
);
}
