import type { Place } from "../types/place";

const API_URL = "https://localhost:7176/api/Places";

export async function searchPlaces(query: string): Promise<Place[]> {
  if (!query) return [];

  const response = await fetch(
    `${API_URL}/search?query=${encodeURIComponent(query)}`
  );

  if (!response.ok) {
    throw new Error("Failed to fetch places");
  }

  return await response.json() as Promise<Place[]>;
}