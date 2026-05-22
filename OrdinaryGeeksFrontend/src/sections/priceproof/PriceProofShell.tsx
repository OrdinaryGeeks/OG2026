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
      <nav className="pp-subnav">
        <Link to="">Search</Link>
        <Link to="watchlist">Watchlist</Link>
        <Link to="my-submissions">My Submissions</Link>
        <Link to="notifications">Notifications</Link>
        <Link to="reports">Reports</Link>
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
