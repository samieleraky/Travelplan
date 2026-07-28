const API_URL = "https://localhost:7176/api/Route";

// Defines the shape of the request sent to backend
export interface RouteRequest {
  fromLatitude: number;
  fromLongitude: number;
  toLatitude: number;
  toLongitude: number;
}

// Defines the shape of the response returned by the backend
export interface RouteResponse {
  distance: number;
  duration: number;

  // Route geometry consists of many [longitude, latitude] coordinates
  geometry: [number, number][];
}

// Calls backend to calculate a route between two points
export async function getRoute(
  request: RouteRequest
): Promise<RouteResponse> {

  // Send POST request to backend with the route data
  const response = await fetch(API_URL, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
    },
    body: JSON.stringify(request),
  });

  if (!response.ok) {
    throw new Error("Failed to fetch route");
  }

  return await response.json();
}