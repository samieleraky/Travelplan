import Sidebar from "../components/Sidebar";
import SearchPanel from "../components/SearchPanel";
import MapView from "../components/MapView";
import "../styles/LandingPage.css";


export default function LandingPage() {

return (

    <div className="landing-page">

<Sidebar/>

<SearchPanel/>


<MapView/>

    </div>

);

}