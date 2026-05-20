import { useState, type FormEvent } from 'react';
import { useNavigate, Link } from 'react-router-dom';
import { api } from '../api/client';
import { useAuthStore } from './authStore';

export function RegisterPage() {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [displayName, setDisplayName] = useState('');
  const [sections, setSections] = useState<string[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const setSession = useAuthStore((s) => s.setSession);
  const nav = useNavigate();

  function toggleSection(s: string) {
    setSections((prev) => prev.includes(s) ? prev.filter((x) => x !== s) : [...prev, s]);
  }

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const { data } = await api.post('/api/auth/register', { email, password, displayName, sections });
      setSession(data.accessToken, data.expiresAt, data.user, data.profiles ?? {});
      nav('/');
    } catch (err: any) {
      setError(err?.response?.data?.message ?? 'Registration failed');
    } finally {
      setBusy(false);
    }
  }

  return (
    <div style={{ maxWidth: 420, margin: '40px auto' }}>
      <h1>Create account</h1>
      <form onSubmit={submit}>
        <div style={{ marginBottom: 12 }}>
          <label>Display name<br />
            <input value={displayName} onChange={(e) => setDisplayName(e.target.value)} required style={{ width: '100%' }} />
          </label>
        </div>
        <div style={{ marginBottom: 12 }}>
          <label>Email<br />
            <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required style={{ width: '100%' }} />
          </label>
        </div>
        <div style={{ marginBottom: 12 }}>
          <label>Password<br />
            <input type="password" value={password} onChange={(e) => setPassword(e.target.value)} required minLength={8} style={{ width: '100%' }} />
          </label>
        </div>
        <fieldset style={{ marginBottom: 12 }}>
          <legend>Enable sections (optional)</legend>
          {(['arcade', 'atelier', 'tlife', 'priceproof'] as const).map((s) => (
            <label key={s} style={{ marginRight: 12 }}>
              <input type="checkbox" checked={sections.includes(s)} onChange={() => toggleSection(s)} />
              {' '}{s}
            </label>
          ))}
        </fieldset>
        {error && <div style={{ color: '#c33', marginBottom: 12 }}>{error}</div>}
        <button type="submit" disabled={busy}>{busy ? 'Creating…' : 'Create account'}</button>
      </form>
      <p>Already have an account? <Link to="/login">Sign in</Link></p>
    </div>
  );
}
