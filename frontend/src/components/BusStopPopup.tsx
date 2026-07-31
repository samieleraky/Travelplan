import { useEffect, useState } from "react";
import {
    getDepartures,
    type BusDeparture,
} from "../services/gtfsService";

type BusStopPopupProps = {
    stopId: string;
};

export default function BusStopPopup({
    stopId,
}: BusStopPopupProps) {

    const [departures, setDepartures] =
        useState<BusDeparture[]>([]);

    const [loading, setLoading] =
        useState(true);

    const [error, setError] =
        useState(false);

    useEffect(() => {
        async function loadDepartures() {
            try {
                setLoading(true);
                setError(false);

                const result =
                    await getDepartures(stopId, 5);

                setDepartures(result);

            } catch (error) {
                console.error(
                    "Failed to load departures:",
                    error
                );

                setError(true);

            } finally {
                setLoading(false);
            }
        }

        loadDepartures();

    }, [stopId]);

    if (loading) {
        return <div>Loading departures...</div>;
    }

    if (error) {
        return <div>Could not load departures.</div>;
    }

    if (departures.length === 0) {
        return <div>No upcoming departures.</div>;
    }

    return (
        <div>
            <strong>Departures</strong>

            {departures.map((departure, index) => (
                <div key={index}>
                    <strong>
                        {departure.line}
                    </strong>{" "}
                    → {departure.destination}

                    <br />

                    {departure.departureTime}
                    {" "}
                    ({departure.minutesUntilDeparture} min)
                </div>
            ))}
        </div>
    );
}