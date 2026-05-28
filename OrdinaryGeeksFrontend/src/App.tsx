import { lazy, Suspense } from 'react';
import { BrowserRouter, Navigate, Routes, Route } from 'react-router-dom';
import { Shell } from './shell/Shell';
import { ProtectedRoute } from './shell/ProtectedRoute';
import { LoginPage } from './auth/LoginPage';
import { RegisterPage } from './auth/RegisterPage';
import { ProfilePage } from './auth/ProfilePage';
import { BudgetShell } from './sections/budget/BudgetShell';
import { GrillCookShell } from './sections/grillcook/GrillCookShell';
import { GroupNoteTakeShell } from './sections/groupnotetake/GroupNoteTakeShell';

// Section shells are lazy so the initial bundle stays small. Each section
// drags in section-specific heavyweights (Arcade: three.js + RJSF + xyflow;
// Atelier/TLife: MUI v6) — kept off the landing-page critical path. Vite
// emits one chunk per dynamic import; the chunk loads when the user first
// navigates into that section and is then cached for the session.
const ArcadeShell = lazy(() => import('./sections/arcade/ArcadeShell').then((m) => ({ default: m.ArcadeShell })));
const AtelierShell = lazy(() => import('./sections/atelier/AtelierShell').then((m) => ({ default: m.AtelierShell })));
const TLifeShell = lazy(() => import('./sections/tlife/TLifeShell').then((m) => ({ default: m.TLifeShell })));
const PriceProofShell = lazy(() => import('./sections/priceproof/PriceProofShell').then((m) => ({ default: m.PriceProofShell })));
const WardrobeShell = lazy(() => import('./sections/wardrobe/WardrobeShell').then((m) => ({ default: m.WardrobeShell })));
const CanvasVoicesShell = lazy(() => import('./sections/canvasvoices/CanvasVoicesShell').then((m) => ({ default: m.CanvasVoicesShell })));
const ImportantDocsShell = lazy(() => import('./sections/importantdocs/ImportantDocsShell').then((m) => ({ default: m.ImportantDocsShell })));
const VersusConnectShell = lazy(() => import('./sections/versusconnect/VersusConnectShell').then((m) => ({ default: m.VersusConnectShell })));
const AdminShell = lazy(() => import('./sections/admin/AdminShell').then((m) => ({ default: m.AdminShell })));
const CasinoShell = lazy(() => import('./sections/casino/CasinoShell').then((m) => ({ default: m.CasinoShell })));
const ShuffleUpShell = lazy(() => import('./sections/shuffleup/ShuffleUpShell').then((m) => ({ default: m.ShuffleUpShell })));

function LandingPage() {
  return (
    <div>
      <section
        style={{
          position: 'relative',
          width: '100%',
          minHeight: 'clamp(280px, 45vh, 520px)',
          display: 'flex',
          flexDirection: 'column',
          alignItems: 'center',
          justifyContent: 'center',
          textAlign: 'center',
          padding: '48px 24px',
          color: '#fff',
          backgroundImage:
            'linear-gradient(rgba(0,0,0,0.45), rgba(0,0,0,0.55)), url(/images/ordinarygeekslandingimage.png)',
          backgroundSize: 'cover',
          backgroundPosition: 'center',
        }}
      >
        <h1 style={{ margin: 0, fontSize: 'clamp(2rem, 5vw, 3.5rem)', textShadow: '0 2px 12px rgba(0,0,0,0.5)' }}>
          Welcome to OrdinaryGeeks
        </h1>
        <p style={{ margin: '16px 0 0', maxWidth: 640, fontSize: 'clamp(1rem, 2vw, 1.25rem)', textShadow: '0 1px 8px rgba(0,0,0,0.5)' }}>
          One account for ArcadeForge, Atelier, Transformative Life, and PriceProof.
        </p>
      </section>
    </div>
  );
}

/** Single fallback for every lazy section. Plain text on purpose — the
 *  surrounding `Shell` already renders the navbar, so the section content
 *  area just needs a low-key "loading" without flashing layout. */
function SectionLoading() {
  return <div style={{ padding: 24, opacity: 0.6 }}>Loading…</div>;
}

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<Shell />}>
          <Route index element={<LandingPage />} />
          <Route path="login" element={<LoginPage />} />
          <Route path="register" element={<RegisterPage />} />
          <Route path="profile" element={<ProtectedRoute><ProfilePage /></ProtectedRoute>} />
          <Route
            path="arcade/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><ArcadeShell /></Suspense>
              </ProtectedRoute>
            }
          />
          <Route
            path="atelier/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><AtelierShell /></Suspense>
              </ProtectedRoute>
            }
          />
          <Route
            path="tlife/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><TLifeShell /></Suspense>
              </ProtectedRoute>
            }
          />
          <Route
            path="priceproof/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><PriceProofShell /></Suspense>
              </ProtectedRoute>
            }
          />
          <Route
            path="wardrobe/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><WardrobeShell /></Suspense>
              </ProtectedRoute>
            }
          />
          <Route path="transform/*" element={<Navigate to="/tlife/photos" replace />} />
          <Route
            path="canvasvoices/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><CanvasVoicesShell /></Suspense>
              </ProtectedRoute>
            }
          />
          <Route
            path="importantdocs/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><ImportantDocsShell /></Suspense>
              </ProtectedRoute>
            }
          />
          <Route
            path="versusconnect/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><VersusConnectShell /></Suspense>
              </ProtectedRoute>
            }
          />
                    <Route
            path="grillcook/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><GrillCookShell /></Suspense>
              </ProtectedRoute>
            }
          />
                    <Route
            path="budget/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><BudgetShell /></Suspense>
              </ProtectedRoute>
            }
          />
          <Route
            path="groupnotetake/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><GroupNoteTakeShell /></Suspense>
              </ProtectedRoute>
            }
          />
          <Route
            path="casino/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><CasinoShell /></Suspense>
              </ProtectedRoute>
            }
          />
          <Route
            path="shuffleup/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><ShuffleUpShell /></Suspense>
              </ProtectedRoute>
            }
          />
          <Route
            path="admin/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><AdminShell /></Suspense>
              </ProtectedRoute>
            }
          />
        </Route>
      </Routes>
    </BrowserRouter>
  );
}
