const API_URL = "https://localhost:7176/api/route";

export type RouteProfile =
  | "transit"
  | "foot-walking"
  | "cycling-regular";

export interface StopMarker {
  stopId: string;
  name: string;
  latitude: number;
  longitude: number;
}

export interface RouteLeg {
  type: "bus" | "walk";
  line?: string;
  destination?: string;
  fromStop: string;
  toStop: string;
  departureTime?: string;
  arrivalTime?: string;
  durationMinutes: number;
  walkDistanceMeters?: number;
  geometry: [number, number][];
  intermediateStops?: StopMarker[];
  routeType?: number; // 0 = tram, 3 = bus — ny
}

export interface TripOption {
  departureTime: string;
  arrivalTime: string;
  durationSeconds: number;
  transferCount: number;
  distance: number;
  geometry: [number, number][];
  legs: RouteLeg[];
}

export interface RouteRequest {
  fromLatitude: number;
  fromLongitude: number;
  toLatitude: number;
  toLongitude: number;
  profile: RouteProfile;
  departureDateTime?: string;
}

export interface RouteResponse {
  distance: number;
  duration: number;
  geometry: [number, number][];
  legs: RouteLeg[];
  options: TripOption[];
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
      departureDateTime: request.departureDateTime,
      profile: request.profile,
    }),
  });

  if (!response.ok) {
    throw new Error("Could not find route.");
  }

  return await response.json();
}