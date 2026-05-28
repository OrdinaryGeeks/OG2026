/**
 * Client-side encryption using the WebCrypto API.
 *
 * Algorithm:
 *  - Key derivation: PBKDF2-SHA-256, 600 000 iterations, 16-byte salt → 32-byte AES key
 *  - Encryption:     AES-256-GCM with a 12-byte random nonce per encryption
 *
 * Output blob layout (binary): [16-byte salt][12-byte nonce][ciphertext + 16-byte tag]
 *
 * The salt is bundled with each blob so the same password produces a different key
 * each time, and so we can re-derive the key on any device without storing it anywhere.
 *
 * The user's password and the derived key are NEVER persisted — they live in memory
 * only during the session (or as long as the user keeps the app open).
 *
 * MUST match exactly:
 *  - the Flutter app's encryption (apps/budget/lib/sync/crypto.dart)
 *  - the historical Angular implementation (Stage 0)
 * The on-disk blob layout is part of the cross-platform contract.
 */

const PBKDF2_ITERATIONS = 600_000;
const SALT_LEN  = 16;
const NONCE_LEN = 12;

async function deriveKey(password: string, salt: Uint8Array): Promise<CryptoKey> {
  const enc = new TextEncoder();
  const baseKey = await crypto.subtle.importKey(
    'raw',
    enc.encode(password),
    { name: 'PBKDF2' },
    false,
    ['deriveKey']
  );
  return crypto.subtle.deriveKey(
    {
      name: 'PBKDF2',
      salt: salt as BufferSource,
      iterations: PBKDF2_ITERATIONS,
      hash: 'SHA-256'
    },
    baseKey,
    { name: 'AES-GCM', length: 256 },
    false,
    ['encrypt', 'decrypt']
  );
}

export async function encryptWithPassword(plaintext: string, password: string): Promise<Uint8Array> {
  const enc = new TextEncoder();
  const salt = crypto.getRandomValues(new Uint8Array(SALT_LEN));
  const nonce = crypto.getRandomValues(new Uint8Array(NONCE_LEN));
  const key = await deriveKey(password, salt);

  const ciphertext = new Uint8Array(
    await crypto.subtle.encrypt({ name: 'AES-GCM', iv: nonce }, key, enc.encode(plaintext))
  );

  const out = new Uint8Array(SALT_LEN + NONCE_LEN + ciphertext.length);
  out.set(salt, 0);
  out.set(nonce, SALT_LEN);
  out.set(ciphertext, SALT_LEN + NONCE_LEN);
  return out;
}

export async function decryptWithPassword(blob: Uint8Array, password: string): Promise<string> {
  if (blob.length < SALT_LEN + NONCE_LEN + 16) {
    throw new Error('Encrypted blob is too short to be valid.');
  }
  const salt  = blob.slice(0, SALT_LEN);
  const nonce = blob.slice(SALT_LEN, SALT_LEN + NONCE_LEN);
  const ct    = blob.slice(SALT_LEN + NONCE_LEN);

  const key = await deriveKey(password, salt);
  let plaintext: ArrayBuffer;
  try {
    plaintext = await crypto.subtle.decrypt({ name: 'AES-GCM', iv: nonce }, key, ct);
  } catch {
    throw new Error('Decryption failed — wrong password or corrupted data.');
  }
  return new TextDecoder().decode(plaintext);
}

export function toBase64(bytes: Uint8Array): string {
  let bin = '';
  for (let i = 0; i < bytes.length; i++) bin += String.fromCharCode(bytes[i]);
  return btoa(bin);
}

export function fromBase64(b64: string): Uint8Array {
  const bin = atob(b64);
  const out = new Uint8Array(bin.length);
  for (let i = 0; i < bin.length; i++) out[i] = bin.charCodeAt(i);
  return out;
}
