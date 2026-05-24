import { create } from 'zustand';

/**
 * Lightweight app lock for the Important-Documents web section. A PIN
 * gates entry into the section's pages; the PIN itself never lives in
 * plaintext — we store SHA-256(salt || pin) in localStorage along with
 * the random salt. The unlock state is in-memory only, so closing the
 * tab or refreshing the page re-locks.
 *
 * This is a UX gate, not a defence against an attacker who already has
 * raw filesystem access — for that, per-document passwords (which feed
 * into the server-side AES-GCM key wrap) are the real protection.
 */

const SALT_KEY = 'ordinarygeeks.idt.pinSalt';
const HASH_KEY = 'ordinarygeeks.idt.pinHash';

interface AppLockState {
  unlocked: boolean;
  hasPin: boolean;
  setUnlocked: (v: boolean) => void;
  refresh: () => void;
  setPin: (pin: string) => Promise<void>;
  clearPin: () => void;
  verifyPin: (pin: string) => Promise<boolean>;
}

function hasPinNow(): boolean {
  return typeof localStorage !== 'undefined' && localStorage.getItem(HASH_KEY) != null;
}

async function sha256Bytes(input: Uint8Array): Promise<Uint8Array> {
  // SubtleCrypto requires an ArrayBuffer-backed view (not SharedArrayBuffer),
  // so we slice into a fresh ArrayBuffer to satisfy the stricter signature.
  const fresh = new Uint8Array(input);
  const buf = await crypto.subtle.digest('SHA-256', fresh.buffer);
  return new Uint8Array(buf);
}

function toBase64(bytes: Uint8Array): string {
  let s = '';
  for (const b of bytes) s += String.fromCharCode(b);
  return btoa(s);
}

function fromBase64(b64: string): Uint8Array {
  const s = atob(b64);
  const out = new Uint8Array(s.length);
  for (let i = 0; i < s.length; i++) out[i] = s.charCodeAt(i);
  return out;
}

function randomSalt(): Uint8Array {
  const a = new Uint8Array(16);
  crypto.getRandomValues(a);
  return a;
}

async function hashPin(pin: string, salt: Uint8Array): Promise<Uint8Array> {
  const enc = new TextEncoder().encode(pin);
  const buf = new Uint8Array(salt.length + enc.length);
  buf.set(salt, 0);
  buf.set(enc, salt.length);
  return sha256Bytes(buf);
}

export const useAppLockStore = create<AppLockState>((set) => ({
  unlocked: !hasPinNow(),
  hasPin: hasPinNow(),
  setUnlocked: (v: boolean) => set({ unlocked: v }),
  refresh: () => {
    const hasPin = hasPinNow();
    set({ hasPin, unlocked: !hasPin ? true : false });
  },
  async setPin(pin: string) {
    const salt = randomSalt();
    const hash = await hashPin(pin, salt);
    localStorage.setItem(SALT_KEY, toBase64(salt));
    localStorage.setItem(HASH_KEY, toBase64(hash));
    set({ hasPin: true, unlocked: true });
  },
  clearPin() {
    localStorage.removeItem(SALT_KEY);
    localStorage.removeItem(HASH_KEY);
    set({ hasPin: false, unlocked: true });
  },
  async verifyPin(pin: string): Promise<boolean> {
    const saltB64 = localStorage.getItem(SALT_KEY);
    const hashB64 = localStorage.getItem(HASH_KEY);
    if (!saltB64 || !hashB64) return false;
    const salt = fromBase64(saltB64);
    const expected = fromBase64(hashB64);
    const actual = await hashPin(pin, salt);
    if (actual.length !== expected.length) return false;
    let ok = 0;
    for (let i = 0; i < actual.length; i++) ok |= actual[i] ^ expected[i];
    if (ok === 0) {
      set({ unlocked: true });
      return true;
    }
    return false;
  },
}));
