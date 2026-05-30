import { lazy, Suspense } from 'react';
import { BrowserRouter, Link, Navigate, Routes, Route } from 'react-router-dom';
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
const GoalsShell = lazy(() => import('./sections/goals/GoalsShell').then((m) => ({ default: m.GoalsShell })));

const SECTIONS: { to: string; name: string; tagline: string; image?: string }[] = [
  { to: '/arcade', name: 'Arcade', tagline: 'Build & play browser games', image: '/images/OrdinaryGeeksArcade.png' },
  { to: '/atelier', name: 'Atelier', tagline: 'A workshop for makers', image: '/images/atelier.png' },
  { to: '/tlife', name: 'Transform Life', tagline: 'Body, mind, spirit & community', image: '/images/transformationworkoutlife.png' },
  { to: '/priceproof', name: 'Price Steal', tagline: 'Catch the best deals', image: '/images/pricesteal.png' },
  { to: '/wardrobe', name: 'Wardrobe', tagline: 'Style yourself', image: '/images/wardrobestyleyourself.png' },
  { to: '/canvasvoices', name: 'Canvas Voices', tagline: 'Collaborative creativity', image: '/images/canvasvoice.png' },
  { to: '/importantdocs', name: 'Documents', tagline: 'The papers that matter', image: '/images/importantDocTracker.png' },
  { to: '/versusconnect', name: 'Versus Connect', tagline: 'Friendly competition', image: '/images/versusconnect.png' },
  { to: '/grillcook', name: 'Grill Cook', tagline: 'Cook smarter on the grill', image: '/images/grillcookoptimizer.png' },
  { to: '/budget', name: 'Budget To The Max', tagline: 'Spend with intent', image: '/images/budgettothemax.png' },
  { to: '/groupnotetake', name: 'Group Note Take', tagline: 'Notes for the whole room', image: '/images/groupnotetake.png' },
  { to: '/goals', name: 'Goal Tracker', tagline: 'Steady progress, every day', image: '/images/goaltracker.png' },
];

function LandingPage() {
  return (
    <div className="og-landing">
      <section style={{ textAlign: 'center', marginBottom: 48 }}>
        <span
          style={{
            display: 'inline-block',
            padding: '6px 14px',
            borderRadius: 999,
            background: 'rgba(59, 130, 246, 0.12)',
            color: 'var(--og-accent-hover)',
            fontSize: '0.85rem',
            fontWeight: 600,
            letterSpacing: '0.04em',
            border: '1px solid rgba(59, 130, 246, 0.25)',
            marginBottom: 24,
          }}
        >
          APPS · GAMES · WEBSITES
        </span>
        <h1
          style={{
            margin: 0,
            fontSize: 'clamp(2.25rem, 6vw, 4.5rem)',
            background: 'linear-gradient(135deg, #fff 0%, #93c5fd 60%, #818cf8 100%)',
            WebkitBackgroundClip: 'text',
            WebkitTextFillColor: 'transparent',
            backgroundClip: 'text',
          }}
        >
          Welcome to OrdinaryGeeks
        </h1>
        <p
          style={{
            margin: '20px auto 0',
            maxWidth: 680,
            fontSize: 'clamp(1rem, 2vw, 1.25rem)',
            color: 'var(--og-text-dim)',
          }}
        >
          One account, every project. ArcadeForge, Atelier, Transformative Life, PriceProof —
          and a growing collection of tools we build for the things we love.
        </p>
      </section>

      <section
        style={{
          display: 'flex',
          justifyContent: 'center',
          marginBottom: 72,
          perspective: '1400px',
        }}
      >
        <div
          style={{
            position: 'relative',
            maxWidth: 520,
            width: '100%',
            borderRadius: 'var(--og-radius)',
            overflow: 'hidden',
            border: '1px solid var(--og-border-strong)',
            background: 'var(--og-surface)',
            boxShadow: 'var(--og-shadow-lg)',
            transform: 'rotateX(2deg)',
            transformStyle: 'preserve-3d',
          }}
        >
          <img
            src="/ordinarygeeksicon.png"
            alt="OrdinaryGeeks"
            style={{
              display: 'block',
              width: '100%',
              height: 'auto',
              objectFit: 'contain',
              padding: '24px',
              background:
                'radial-gradient(circle at center, rgba(59,130,246,0.15) 0%, transparent 70%)',
            }}
          />
          <div
            style={{
              position: 'absolute',
              inset: 0,
              pointerEvents: 'none',
              background:
                'linear-gradient(180deg, rgba(255,255,255,0.06) 0%, transparent 30%, transparent 80%, rgba(0,0,0,0.25) 100%)',
            }}
          />
        </div>
      </section>

      <section>
        <div style={{ textAlign: 'center', marginBottom: 32 }}>
          <h2 style={{ fontSize: 'clamp(1.5rem, 3vw, 2rem)', margin: 0 }}>Explore the collection</h2>
          <p style={{ margin: '8px 0 0', color: 'var(--og-text-muted)' }}>
            Pick a project to jump in.
          </p>
        </div>
        <div className="og-landing-grid">
          {SECTIONS.map((s) => (
            <Link
              key={s.to}
              to={s.to}
              className="og-card"
              style={{
                display: 'flex',
                flexDirection: 'column',
                background: 'var(--og-surface)',
                border: '1px solid var(--og-border)',
                borderRadius: 'var(--og-radius)',
                overflow: 'hidden',
                textDecoration: 'none',
                color: 'var(--og-text)',
                transition: 'transform 0.18s ease, border-color 0.18s ease, box-shadow 0.18s ease',
              }}
            >
              {s.image && (
                <div
                  style={{
                    aspectRatio: '16 / 10',
                    background: '#0b0d12',
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'center',
                    overflow: 'hidden',
                  }}
                >
                  <img
                    src={s.image}
                    alt={s.name}
                    style={{
                      width: '100%',
                      height: '100%',
                      objectFit: 'contain',
                    }}
                  />
                </div>
              )}
              <div style={{ padding: '16px 18px' }}>
                <div style={{ fontWeight: 700, fontSize: '1.05rem' }}>{s.name}</div>
                <div style={{ color: 'var(--og-text-dim)', fontSize: '0.9rem', marginTop: 4 }}>
                  {s.tagline}
                </div>
              </div>
            </Link>
          ))}
        </div>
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
            path="goals/*"
            element={
              <ProtectedRoute>
                <Suspense fallback={<SectionLoading />}><GoalsShell /></Suspense>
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
