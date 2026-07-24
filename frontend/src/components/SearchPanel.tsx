import "../styles/SearchPanel.css";

export default function SearchPanel(){

    return(

        <div className="search-panel">

            <h1>Where do you want to go?</h1>

            <input placeholder="From"/>

            <input placeholder="To"/>

            <button>Find Route</button>

            <div className="nearby">

                <h3>Nearby Departures</h3>

            </div>

        </div>

    )

}