import "../styles/SearchPanel.css";

export default function SearchPanel(){

    return(

        <div className="search-panel">

            <h1>Explore Tenerife</h1>

            <p>Plan your trip using, bus, tram and ferry</p>

            <input 
            type="text"
            placeholder="From"
            />

            <input
            type="text"
            placeholder="To"

/>


            <button>Find Route</button>

            <div className="card">

                <h3>Nearby Departures</h3>

                <p>No Departures yet.</p>

            </div>

        </div>

    )

}