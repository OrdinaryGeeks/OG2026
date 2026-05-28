import { useState } from 'react';
import { useAuthStore } from './authStore';

const TABS = ['Account', 'Arcade', 'Atelier', 'TLife', 'PriceProof', 'VersusConnect', 'Wardrobe'] as const;
type Tab = typeof TABS[number];

type EnableableSection = 'arcade' | 'atelier' | 'tlife' | 'priceproof' | 'versusconnect';

export function ProfilePage() {
  const [tab, setTab] = useState<Tab>('Account');
  const { user, profiles, clear, enableSection } = useAuthStore();

  if (!user) return null;

  return (
    <div style={{ maxWidth: 720, margin: '24px auto' }}>
      <h1>Profile</h1>
      <div style={{ display: 'flex', gap: 4, borderBottom: '1px solid #ccc', marginBottom: 16 }}>
        {TABS.map((t) => (
          <button
            key={t}
            onClick={() => setTab(t)}
            style={{
              padding: '8px 16px',
              border: 'none',
              background: tab === t ? '#eee' : 'transparent',
              borderBottom: tab === t ? '2px solid #333' : '2px solid transparent',
              cursor: 'pointer',
            }}
          >
            {t}
          </button>
        ))}
      </div>

      {tab === 'Account' && (
        <section>
          <p><strong>Email:</strong> {user.email}</p>
          <p><strong>Display name:</strong> {user.displayName}</p>
          <p><strong>Roles:</strong> {user.roles.join(', ') || '—'}</p>
          <button onClick={clear}>Sign out</button>
        </section>
      )}
      {tab === 'Arcade' && <SectionTab name="arcade" profile={profiles.arcade} onEnable={enableSection} />}
      {tab === 'Atelier' && <SectionTab name="atelier" profile={profiles.atelier} onEnable={enableSection} />}
      {tab === 'TLife' && <SectionTab name="tlife" profile={profiles.tlife} onEnable={enableSection} />}
      {tab === 'PriceProof' && <SectionTab name="priceproof" profile={profiles.priceproof} onEnable={enableSection} />}
      {tab === 'VersusConnect' && <SectionTab name="versusconnect" profile={profiles.versusconnect} onEnable={enableSection} />}
      {tab === 'Wardrobe' && <WardrobeTab />}
    </div>
  );
}

function WardrobeTab() {
  return (
    <section>
      <p>Wardrobe is a local-only catalog of your clothing and outfits, stored in your browser keyed to your account.</p>
      <p>Open <a href="/wardrobe">/wardrobe</a> to start cataloging.</p>
    </section>
  );
}

function SectionTab({
  name,
  profile,
  onEnable,
}: {
  name: EnableableSection;
  profile: unknown;
  onEnable: (s: EnableableSection) => Promise<void>;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  if (!profile) {
    async function handleEnable() {
      setBusy(true);
      setError(null);
      try {
        await onEnable(name);
      } catch (err: any) {
        setError(err?.response?.data?.message ?? 'Failed to enable section');
      } finally {
        setBusy(false);
      }
    }
    return (
      <section>
        <p>You haven't enabled <strong>{name}</strong> yet.</p>
        <button onClick={handleEnable} disabled={busy}>
          {busy ? 'Enabling…' : `Enable ${name}`}
        </button>
        {error && <p style={{ color: '#c33', marginTop: 8 }}>{error}</p>}
      </section>
    );
  }
  return (
    <section>
      <pre style={{ background: '#f5f5f5', padding: 12 }}>{JSON.stringify(profile, null, 2)}</pre>
    </section>
  );
}
