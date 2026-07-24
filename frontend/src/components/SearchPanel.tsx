import { FaLocationDot } from "react-icons/fa6";
import { HiOutlineSwitchVertical } from "react-icons/hi";
import { FaClock } from "react-icons/fa";
import "../styles/SearchPanel.css";

export default function SearchPanel() {
  return (
    <div className="search-panel">


      <h1>Hi, Where do you want to go?</h1>

      <div className="input-group">
        <label>From</label>

        <div className="input-wrapper">
          <FaLocationDot />
          <input
            type="text"
            placeholder="Start"
          />
        </div>
      </div>

      <button className="swap-button">
        <HiOutlineSwitchVertical />
      </button>

      <div className="input-group">
        <label>To</label>

        <div className="input-wrapper">
          <FaLocationDot />
          <input
            type="text"
            placeholder="Destination"
          />
        </div>
      </div>

      <button className="departure-button">
        <FaClock />
        Depart now
      </button>

      <button className="route-button">
        Find Route
      </button>

    </div>
  );
}