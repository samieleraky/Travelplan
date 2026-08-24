import { useState } from "react";

import Header from "../components/Header";
import SearchPanel, { type RouteData } from "../components/SearchPanel";
import MapView from "../components/MapView";
import RouteInfo from "../components/RouteInfo";

import type { NearbyStop } from "../services/gtfsService";
import type { RouteStopMarker } from "../components/MapView";

import "../styles/LandingPage.css";

type MobileView = "list" | "map";

export default function LandingPage() {
  const [route, setRoute] = useState<RouteData | null>(null);
  const [nearbyStops, setNearbyStops] = useState<NearbyStop[]>([]);
  const [selectedOptionIndex, setSelectedOptionIndex] = useState(0);
  const [mobileView, setMobileView] = useState<MobileView>("list");

  const handleSetRoute = (newRoute: RouteData) => {
    setRoute(newRoute);
    setSelectedOptionIndex(0);
    setMobileView("list");
  };

  const selectedOption = route?.options?.[selectedOptionIndex];

  // Saml mellemstop fra alle bus-ben i den valgte rejse, til visning på kortet.
  // Hvert stop mærkes med linje + om det er tram, så prikken på kortet kan
  // farves som resten af det ben (tram = turkis, bus = pr.-linje-farve).
 const busStops: RouteStopMarker[] =
  selectedOption?.legs
    .filter((leg) => leg.type === "bus")
    .flatMap((leg) =>
      (leg.intermediateStops ?? []).map((stop) => ({
        ...stop,
        isTram: leg.routeType === 0,
        line: leg.line,
      }))
    ) ?? [];

  return (
    <div className="landing-page">
      <Header />

      <div className="app-mobile-toggle">
        <button
          type="button"
          className={mobileView === "list" ? "active" : ""}
          onClick={() => setMobileView("list")}
        >
          Liste
        </button>
        <button
          type="button"
          className={mobileView === "map" ? "active" : ""}
          onClick={() => setMobileView("map")}
        >
          Kort
        </button>
      </div>

      <div className={`app-body app-body-${mobileView}`}>
        <div className="app-panel">
          <SearchPanel setRoute={handleSetRoute} setNearbyStops={setNearbyStops} />

          {route && route.options.length > 0 && (
            <RouteInfo
              options={route.options}
              selectedIndex={selectedOptionIndex}
              onSelect={setSelectedOptionIndex}
            />
          )}
        </div>

        <div className="app-map">
          <MapView
            geometry={selectedOption?.geometry ?? route?.geometry ?? []}
            legs={selectedOption?.legs}
            nearbyStops={nearbyStops}
            busStops={busStops}
          />
        </div>
      </div>
    </div>
  );
}
