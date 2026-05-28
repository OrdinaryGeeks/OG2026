import { Link, Navigate, Route, Routes } from 'react-router-dom';
import { ItemSearchPage } from './pages/ItemSearchPage';
import { ItemDetailPage } from './pages/ItemDetailPage';
import { SubmitPricePage } from './pages/SubmitPricePage';
import { WatchlistPage } from './pages/WatchlistPage';
import { NotificationsPage } from './pages/NotificationsPage';
import { ReportsPage } from './pages/ReportsPage';
import { MySubmissionsPage } from './pages/MySubmissionsPage';
import './priceproof.css';

export function PriceProofShell() {
  return (
    <div className="priceproof-shell">
      <div className="pp-header">
        <img
          src="/images/pricesteal.png"
          alt="Price Steal"
          style={{ height: 32, width: 'auto', display: 'block' }}
        />
        <h1 className="pp-title">Price Steal</h1>
      </div>
      <nav className="pp-subnav">
        {/* Absolute paths: React Router 7 resolves relative `to` against
            the current URL, so a relative "watchlist" link compounds to
            /priceproof/watchlist/watchlist on each click. */}
        <Link to="/priceproof">Search</Link>
        <Link to="/priceproof/watchlist">Watchlist</Link>
        <Link to="/priceproof/my-submissions">My Submissions</Link>
        <Link to="/priceproof/notifications">Notifications</Link>
        <Link to="/priceproof/reports">Reports</Link>
      </nav>
      <Routes>
        <Route index element={<ItemSearchPage />} />
        <Route path="items/:slug" element={<ItemDetailPage />} />
        <Route path="items/:slug/submit" element={<SubmitPricePage />} />
        <Route path="watchlist" element={<WatchlistPage />} />
        <Route path="my-submissions" element={<MySubmissionsPage />} />
        <Route path="notifications" element={<NotificationsPage />} />
        <Route path="reports" element={<ReportsPage />} />
        <Route path="*" element={<Navigate to="" replace />} />
      </Routes>
    </div>
  );
}
