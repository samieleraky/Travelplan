const API_URL = "https://localhost:7176/api/GTFS";

export interface NearbyStop {
    stopId: string;
    name: string;
    latitude: number;
    longitude: number;
    distance: number;
}

export interface BusDeparture {
    line: string;
    destination: string;
    departureTime: string;
    minutesUntilDeparture: number;
}


export async function getNearbyStops(
    latitude: number,
    longitude: number
): Promise<NearbyStop[]> {

    const response = await fetch(`${API_URL}/nearby`, {
        method: "POST",
        headers: {
            "Content-Type": "application/json"
        },
        body: JSON.stringify({
            latitude,
            longitude,
            count: 5
        })
    });

    if (!response.ok)
        throw new Error("Could not fetch nearby stops.");

    return await response.json();
}

export async function getDepartures(
    stopId: string,
    count: number = 5
): Promise<BusDeparture[]> {

    const response = await fetch(
        `${API_URL}/${stopId}/departures?count=${count}`
    );

    if (!response.ok) {
        throw new Error("Could not fetch departures.");
    }

    return await response.json();
}