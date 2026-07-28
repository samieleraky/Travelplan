const API_URL = "https://localhost:7176/api/Route";

// Transportformer som OpenRouteService understøtter
export type RouteProfile =
  | "driving-car"
  | "foot-walking"
  | "cycling-regular";

export interface RouteRequest {
  fromLatitude: number;
  fromLongitude: number;

  toLatitude: number;
  toLongitude: number;

  profile: RouteProfile;
}

export interface RouteResponse {
  distance: number;
  duration: number;
  geometry: [number, number][];
}

export async function getRoute(
  request: RouteRequest
): Promise<RouteResponse> {

  const response = await fetch(API_URL, {
    method: "POST",

    headers: {
      "Content-Type": "application/json",
    },

    body: JSON.stringify(request),
  });

  if (!response.ok) {
    const errorText = await response.text();

    console.error(
      "Route API error:",
      errorText
    );

    throw new Error("Failed to fetch route");
  }

  return await response.json();
}