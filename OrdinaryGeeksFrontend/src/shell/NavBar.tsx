import { Link, NavLink } from 'react-router-dom';
import { useAuthStore } from '@/auth/authStore';
import './shell.css';

interface NavLinkItem {
  to: string;
  label: string;
  image?: string;
}

const SECTION_LINKS: NavLinkItem[] = [
  { to: '/arcade', label: 'Arcade', image: '/images/OrdinaryGeeksArcade.png' },
  { to: '/atelier', label: 'Atelier', image: '/images/atelier.png' },
  { to: '/tlife', label: 'Transform Life', image: '/images/transformationworkoutlife.png' },
  { to: '/priceproof', label: 'Price Steal', image: '/images/pricesteal.png' },
  { to: '/wardrobe', label: 'Wardrobe', image: '/images/wardrobestyleyourself.png' },
  { to: '/canvasvoices', label: 'Canvas Voices', image: '/images/canvasvoice.png' },
  { to: '/importantdocs', label: 'Documents', image: '/images/importantDocTracker.png' },
  { to: '/versusconnect', label: 'Versus Connect', image: '/images/versusconnect.png' },
  { to: '/grillcook', label: 'Grill Cook', image: '/images/grillcookoptimizer.png' },
  { to: '/budget', label: 'Budget', image: '/images/budgettothemax.png' },
  { to: '/groupnotetake', label: 'Group Notes', image: '/images/groupnotetake.png' },
  { to: '/casino', label: 'Casino' },
  { to: '/shuffleup', label: 'ShuffleUp' },
  { to: '/goals', label: 'Goal Tracker', image: '/images/goaltracker.png' },
];

function ProfileIcon() {
  return (
    <svg
      className="og-navbar-link-svg"
      width="20" height="20" viewBox="0 0 24 24" fill="none"
      stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round"
      aria-hidden="true"
    >
      <circle cx="12" cy="8" r="4" />
      <path d="M4 21c0-4 4-7 8-7s8 3 8 7" />
    </svg>
  );
}

function AdminIcon() {
  return (
    <svg
      className="og-navbar-link-svg"
      width="20" height="20" viewBox="0 0 24 24" fill="none"
      stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round"
      aria-hidden="true"
    >
      <path d="M12 2 4 5v6c0 5 3.5 9 8 11 4.5-2 8-6 8-11V5l-8-3Z" />
    </svg>
  );
}

export function NavBar() {
  const isAdmin = useAuthStore(
    (s) => s.user?.roles?.includes('Admin') ?? false,
  );
  return (
    <nav className="og-navbar">
      <Link to="/" className="og-navbar-brand" aria-label="Ordinary Geeks home">
        <img
          src="/ordinarygeeksicon.png"
          alt="Ordinary Geeks"
          className="og-navbar-logo"
        />
        <span className="og-navbar-brand-text">OrdinaryGeeks</span>
      </Link>
      <div className="og-navbar-links" role="navigation">
        {SECTION_LINKS.map((s) => (
          <NavLink
            key={s.to}
            to={s.to}
            className="og-navbar-link"
            title={s.label}
            aria-label={s.label}
          >
            {s.image ? (
              <img
                src={s.image}
                alt=""
                className="og-navbar-link-icon"
                loading="lazy"
              />
            ) : (
              <span className="og-navbar-link-icon og-navbar-link-icon--text" aria-hidden="true">
                {s.label.charAt(0)}
              </span>
            )}
            <span className="og-navbar-link-label">{s.label}</span>
          </NavLink>
        ))}
        {isAdmin && (
          <NavLink
            to="/admin"
            className="og-navbar-link"
            title="Admin"
            aria-label="Admin"
          >
            <AdminIcon />
            <span className="og-navbar-link-label">Admin</span>
          </NavLink>
        )}
      </div>
      <div className="og-navbar-auth">
        <NavLink
          to="/profile"
          className="og-navbar-link og-navbar-link--profile"
          title="Profile"
          aria-label="Profile"
        >
          <ProfileIcon />
          <span className="og-navbar-link-label">Profile</span>
        </NavLink>
      </div>
    </nav>
  );
}
