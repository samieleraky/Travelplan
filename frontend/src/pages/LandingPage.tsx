import { useState } from "react";

import Sidebar from "../components/Sidebar";
import SearchPanel from "../components/SearchPanel";
import MapView from "../components/MapView";
import RouteInfo from "../components/RouteInfo";

import "../styles/LandingPage.css";

export interface RouteData {
  distance: number;
  duration: number;
  geometry: [number, number][];
}

export default function LandingPage() {
  const [route, setRoute] = useState<RouteData | null>(null);

  return (
    <div className="landing-page">
      <Sidebar />

      <SearchPanel setRoute={setRoute} />

      <MapView geometry={route?.geometry ?? []} />

      {route && (
        <RouteInfo
          distance={route.distance}
          duration={route.duration}
        />
      )}
    </div>
  );
}