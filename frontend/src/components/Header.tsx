import "../styles/Header.css";

export default function Header() {
  return (
    <header className="app-header">
      <div className="app-header-brand">
        <span className="app-header-logo-badge">
          <img src="/Vigoo.png" alt="" className="app-header-logo-image" />
        </span>
        <span className="app-header-name">Vigoo</span>
      </div>

      <nav className="app-header-nav">
        <a className="app-header-link" href="#">
          Rejseplan
        </a>
        <a className="app-header-link" href="#">
          Afgange
        </a>
        <a className="app-header-link" href="#">
          Gemte
        </a>
      </nav>
    </header>
  );
}
