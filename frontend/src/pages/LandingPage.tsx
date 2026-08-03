import { useState } from "react";

import Sidebar from "../components/Sidebar";
import SearchPanel from "../components/SearchPanel";
import MapView from "../components/MapView";
import RouteInfo, {
  type RouteLeg,
} from "../components/RouteInfo";

import type { NearbyStop } from "../services/gtfsService";

import "../styles/LandingPage.css";

export interface RouteData {
  distance: number;
  duration: number;
  geometry: [number, number][];
  legs: RouteLeg[];
}

export default function LandingPage() {
  const [route, setRoute] =
    useState<RouteData | null>(null);

  const [nearbyStops, setNearbyStops] =
    useState<NearbyStop[]>([]);

  return (
    <div className="landing-page">

      <Sidebar />

      <SearchPanel
        setRoute={setRoute}
        setNearbyStops={setNearbyStops}
      />

      <MapView
        geometry={route?.geometry ?? []}
        nearbyStops={nearbyStops}
      />

      {route && (
        <RouteInfo
          distance={route.distance}
          duration={route.duration}
          legs={route.legs}
        />
      )}

    </div>
  );
}