import { useState } from "react";

import Sidebar from "../components/Sidebar";
import SearchPanel, { type RouteData } from "../components/SearchPanel";
import MapView from "../components/MapView";
import RouteInfo from "../components/RouteInfo";

import type { NearbyStop } from "../services/gtfsService";

import "../styles/LandingPage.css";

export default function LandingPage() {
  const [route, setRoute] = useState<RouteData | null>(null);
  const [nearbyStops, setNearbyStops] = useState<NearbyStop[]>([]);
  const [selectedOptionIndex, setSelectedOptionIndex] = useState(0);

  const handleSetRoute = (newRoute: RouteData) => {
    setRoute(newRoute);
    setSelectedOptionIndex(0);
  };

  const selectedOption = route?.options?.[selectedOptionIndex];

  return (
    <div className="landing-page">

      <Sidebar />

      <SearchPanel
        setRoute={handleSetRoute}
        setNearbyStops={setNearbyStops}
      />

      <MapView
        geometry={selectedOption?.geometry ?? route?.geometry ?? []}
        nearbyStops={nearbyStops}
      />

      {route && route.options && route.options.length > 0 && (
        <RouteInfo
          options={route.options}
          selectedIndex={selectedOptionIndex}
          onSelect={setSelectedOptionIndex}
        />
      )}

    </div>
  );
}