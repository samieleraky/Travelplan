import "../styles/Sidebar.css";


import {
    FaCompass, 
    FaRoute,
    FaBookmark,
    FaCog
} from "react-icons/fa";

export default function Sidebar(){

    return(

        <div className="sidebar">

            <div className="logo">

                VGo

                </div>

                <div className="menu">

                <button>
                    <FaCompass/>
                    <span>Explore</span>
                </button>

                <button>
                    <FaRoute/>
                    <span>Trips</span>

                </button>

                <button>
<FaBookmark/>
<span>Saved</span>
                    </button>

                    <button>
<FaCog/>
<span>More</span>

                    </button>

                </div>

        </div>

    )

}