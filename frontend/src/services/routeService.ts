const API_URL = "https://localhost:7176/api/route";

export type RouteProfile =
  | "driving-car"
  | "foot-walking"
  | "cycling-regular";

export interface RouteLeg {
  line: string;
  destination: string;
  fromStop: string;
  toStop: string;
  departureTime: string;
  arrivalTime: string;
  durationMinutes: number;
  geomatry:[number, number][];
}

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
  legs: RouteLeg[];
}

export async function getRoute(
  request: RouteRequest
): Promise<RouteResponse> {
  const response = await fetch(API_URL, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
    },
    body: JSON.stringify({
      fromLatitude: request.fromLatitude,
      fromLongitude: request.fromLongitude,
      toLatitude: request.toLatitude,
      toLongitude: request.toLongitude,
    }),
  });

  if (!response.ok) {
    throw new Error("Could not find route.");
  }

  return await response.json();
}