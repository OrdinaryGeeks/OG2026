import { useState } from 'react';
import { useAuthStore } from './authStore';

const TABS = ['Account', 'Arcade', 'Atelier', 'TLife', 'PriceProof', 'Wardrobe'] as const;
type Tab = typeof TABS[number];

export function ProfilePage() {
  const [tab, setTab] = useState<Tab>('Account');
  const { user, profiles, clear } = useAuthStore();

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
      {tab === 'Arcade' && <SectionTab name="arcade" profile={profiles.arcade} />}
      {tab === 'Atelier' && <SectionTab name="atelier" profile={profiles.atelier} />}
      {tab === 'TLife' && <SectionTab name="tlife" profile={profiles.tlife} />}
      {tab === 'PriceProof' && <SectionTab name="priceproof" profile={profiles.priceproof} />}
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

function SectionTab({ name, profile }: { name: string; profile: unknown }) {
  if (!profile) {
    return (
      <section>
        <p>You haven't enabled <strong>{name}</strong> yet.</p>
        <button>Enable {name}</button>
      </section>
    );
  }
  return (
    <section>
      <pre style={{ background: '#f5f5f5', padding: 12 }}>{JSON.stringify(profile, null, 2)}</pre>
    </section>
  );
}
