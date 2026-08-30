import { useEffect, useState } from "react";
import {
    getDepartures,
    type BusDeparture,
} from "../services/gtfsService";

import "../styles/BusStopPopup.css";

type BusStopPopupProps = {
    stopId: string;
    isTram?: boolean;
};

// Officielle operatør-sider til fulde køreplaner og driftsopdateringer —
// vi viser kun de næste afgange her, ikke afvigelser/driftsforstyrrelser.
const TITSA_URL = "https://titsa.com/";
const METROTENERIFE_URL = "https://metrotenerife.com/en/routes-and-timetables/";

export default function BusStopPopup({
    stopId,
    isTram = false,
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

    const operatorLink = (
        <a
            className="bus-popup-operator-link"
            href={isTram ? METROTENERIFE_URL : TITSA_URL}
            target="_blank"
            rel="noopener noreferrer"
        >
            {isTram ? "Tram times & updates on metrotenerife.com" : "Bus times & updates on titsa.com"}
        </a>
    );

    if (loading) {
        return (
            <div className="bus-popup-status">
                Loading departures...
            </div>
        );
    }

    if (error) {
        return (
            <div className="bus-popup">
                <div className="bus-popup-status error">
                    Could not load departures.
                </div>
                {operatorLink}
            </div>
        );
    }

    if (departures.length === 0) {
        return (
            <div className="bus-popup">
                <div className="bus-popup-status">
                    No upcoming departures.
                </div>
                {operatorLink}
            </div>
        );
    }

    return (
        <div className="bus-popup">

            <div className="bus-popup-title">
                Departures
            </div>

            <div className="bus-departures">

                {departures.map((departure, index) => (
                    <div
                        className="bus-departure"
                        key={`${departure.line}-${departure.departureTime}-${index}`}
                    >

                        <div className="bus-line">
                            {departure.line}
                        </div>

                        <div className="bus-departure-info">

                            <div className="bus-destination">
                                {departure.destination}
                            </div>

                            <div className="bus-time">
                                <strong>
                                    {departure.departureTime}
                                </strong>

                                <span>
                                    {departure.minutesUntilDeparture} min
                                </span>
                            </div>

                        </div>

                    </div>
                ))}

            </div>

            {operatorLink}

        </div>
    );
}