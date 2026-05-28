import { Link, NavLink } from 'react-router-dom';
import { useAuthStore } from '@/auth/authStore';
import './shell.css';

export function NavBar() {
  const isAdmin = useAuthStore(
    (s) => s.user?.roles?.includes('Admin') ?? false,
  );
  return (
    <nav className="og-navbar">
      <Link to="/" className="og-navbar-brand">OrdinaryGeeks</Link>
      <div className="og-navbar-links">
        <NavLink to="/arcade" className="og-navbar-link">Arcade</NavLink>
        <NavLink to="/atelier" className="og-navbar-link">Atelier</NavLink>
        <NavLink to="/tlife" className="og-navbar-link">Transform Life</NavLink>
        <NavLink to="/priceproof" className="og-navbar-link">Price Steal</NavLink>
        <NavLink to="/wardrobe" className="og-navbar-link">Wardrobe</NavLink>
        <NavLink to="/canvasvoices" className="og-navbar-link">Canvas Voices</NavLink>
        <NavLink to="/importantdocs" className="og-navbar-link">Documents</NavLink>
        <NavLink to="/versusconnect" className="og-navbar-link">Versus Connect</NavLink>
                <NavLink to="/grillcook" className="og-navbar-link">Grill Cook</NavLink>
                        <NavLink to="/budget" className="og-navbar-link">Budget To The Max</NavLink>
                        <NavLink to="/groupnotetake" className="og-navbar-link">Group Note Take</NavLink>
        <NavLink to="/casino" className="og-navbar-link">Casino Tracker</NavLink>
        <NavLink to="/shuffleup" className="og-navbar-link">ShuffleUp</NavLink>
        {isAdmin && (
          <NavLink to="/admin" className="og-navbar-link">Admin</NavLink>
        )}
      </div>
      <div className="og-navbar-auth">
        <NavLink to="/profile" className="og-navbar-link">Profile</NavLink>
      </div>
    </nav>
  );
}
