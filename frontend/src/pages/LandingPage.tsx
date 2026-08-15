import { useState } from "react";

import Sidebar from "../components/Sidebar";
import SearchPanel, { type RouteData } from "../components/SearchPanel";
import MapView from "../components/MapView";
import RouteInfo from "../components/RouteInfo";

import type { NearbyStop } from "../services/gtfsService";
import type { StopMarker } from "../services/routeService";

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

  // Saml mellemstop fra alle bus-ben i den valgte rejse, til visning på kortet
  const busStops: StopMarker[] =
    selectedOption?.legs
      .filter((leg) => leg.type === "bus")
      .flatMap((leg) => leg.intermediateStops ?? []) ?? [];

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
        busStops={busStops}
      />

      {route && route.options.length > 0 && (
        <RouteInfo
          options={route.options}
          selectedIndex={selectedOptionIndex}
          onSelect={setSelectedOptionIndex}
        />
      )}

    </div>
  );
}