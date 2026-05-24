import { Link, NavLink } from 'react-router-dom';
import './shell.css';

export function NavBar() {
  return (
    <nav className="og-navbar">
      <Link to="/" className="og-navbar-brand">OrdinaryGeeks</Link>
      <div className="og-navbar-links">
        <NavLink to="/arcade" className="og-navbar-link">Arcade</NavLink>
        <NavLink to="/atelier" className="og-navbar-link">Atelier</NavLink>
        <NavLink to="/tlife" className="og-navbar-link">TLife</NavLink>
        <NavLink to="/priceproof" className="og-navbar-link">PriceProof</NavLink>
        <NavLink to="/wardrobe" className="og-navbar-link">Wardrobe</NavLink>
        <NavLink to="/transform" className="og-navbar-link">Transform</NavLink>
        <NavLink to="/canvasvoices" className="og-navbar-link">Canvas Voices</NavLink>
        <NavLink to="/importantdocs" className="og-navbar-link">Documents</NavLink>
      </div>
      <div className="og-navbar-auth">
        <NavLink to="/profile" className="og-navbar-link">Profile</NavLink>
      </div>
    </nav>
  );
}
