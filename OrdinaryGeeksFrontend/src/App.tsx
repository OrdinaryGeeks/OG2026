import { lazy, Suspense } from 'react';
import { BrowserRouter, Routes, Route } from 'react-router-dom';
import { Shell } from './shell/Shell';
import { ProtectedRoute } from './shell/ProtectedRoute';
import { LoginPage } from './auth/LoginPage';
import { RegisterPage } from './auth/RegisterPage';
import { ProfilePage } from './auth/ProfilePage';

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
const TransformShell = lazy(() => import('./sections/transform/TransformShell').then((m) => ({ default: m.TransformShell })));
const CanvasVoicesShell = lazy(() => import('./sections/canvasvoices/CanvasVoicesShell').then((m) => ({ default: m.CanvasVoicesShell })));
const ImportantDocsShell = lazy(() => import('./sections/importantdocs/ImportantDocsShell').then((m) => ({ default: m.ImportantDocsShell })));

function LandingPage() {
  return (
    <div>
      <h1>Welcome to OrdinaryGeeks</h1>
      <p>One account for ArcadeForge, Atelier, TransformativeWorkoutLife, and PriceProof.</p>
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
          <Route
            path="transform/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><TransformShell /></Suspense>
              </ProtectedRoute>
            }
          />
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
        </Route>
      </Routes>
    </BrowserRouter>
  );
}
