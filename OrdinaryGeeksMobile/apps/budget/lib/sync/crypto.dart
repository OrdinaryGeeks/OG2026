// ─────────────────────────────────────────────────────────────────────────────
// Client-side encryption for Budget mobile.
//
// CROSS-PLATFORM CONTRACT — this file MUST produce blobs that the React
// web client's `sync/crypto.ts` can decrypt with the same password, and
// vice versa. If you change anything in this file, change `crypto.ts` to
// match (or you'll break sync between phone and web silently — the server
// stores the encrypted bytes blindly and can't detect format drift).
//
// Algorithm:
//  - Key derivation: PBKDF2-SHA-256, 600 000 iterations, 16-byte salt
//    → 32-byte AES key
//  - Encryption:     AES-256-GCM, 12-byte random nonce per encryption
//
// Output blob layout (raw bytes):
//   [16-byte salt][12-byte nonce][ciphertext || 16-byte GCM tag]
//
// The salt is bundled with each blob so the same password derives a fresh
// key each encryption (defends against rainbow tables) and so the receiver
// can rederive the key without knowing the salt out-of-band.
//
// Password and derived key live in memory only. Never persist either.
// ─────────────────────────────────────────────────────────────────────────────

import 'dart:convert';
import 'dart:math';
import 'dart:typed_data';
import 'package:cryptography/cryptography.dart';

const int _pbkdf2Iterations = 600000;
const int _saltLen  = 16;
const int _nonceLen = 12;
const int _tagLen   = 16; // GCM tag

final _secureRandom = Random.secure();

Uint8List _randomBytes(int n) {
  final out = Uint8List(n);
  for (var i = 0; i < n; i++) {
    out[i] = _secureRandom.nextInt(256);
  }
  return out;
}

/// Derive a 32-byte AES-GCM key from [password] + [salt] using PBKDF2-SHA-256.
Future<SecretKey> _deriveKey(String password, List<int> salt) async {
  final pbkdf2 = Pbkdf2(
    macAlgorithm: Hmac.sha256(),
    iterations: _pbkdf2Iterations,
    bits: 256, // 32 bytes
  );
  return pbkdf2.deriveKeyFromPassword(password: password, nonce: salt);
}

/// Encrypt [plaintext] under [password]. Returns the full blob:
/// `[salt][nonce][ciphertext][tag]`.
///
/// Throws [ArgumentError] if [password] is empty.
Future<Uint8List> encryptWithPassword(String plaintext, String password) async {
  if (password.isEmpty) {
    throw ArgumentError('password must not be empty');
  }

  final algorithm = AesGcm.with256bits();
  final salt  = _randomBytes(_saltLen);   // 16 random bytes
  final nonce = _randomBytes(_nonceLen);  // 12 random bytes
  final key   = await _deriveKey(password, salt);

  final secretBox = await algorithm.encrypt(
    utf8.encode(plaintext),
    secretKey: key,
    nonce: nonce,
  );

  // secretBox: cipherText + mac.bytes (= 16-byte GCM tag)
  final out = BytesBuilder(copy: false)
    ..add(salt)
    ..add(nonce)
    ..add(secretBox.cipherText)
    ..add(secretBox.mac.bytes);

  return out.toBytes();
}

/// Decrypt a blob produced by [encryptWithPassword]. Throws on wrong password
/// or tampered data (the GCM tag check catches both).
Future<String> decryptWithPassword(Uint8List blob, String password) async {
  if (blob.length < _saltLen + _nonceLen + _tagLen) {
    throw const FormatException('Encrypted blob is too short to be valid.');
  }

  final salt  = blob.sublist(0, _saltLen);
  final nonce = blob.sublist(_saltLen, _saltLen + _nonceLen);
  final ctAndTag = blob.sublist(_saltLen + _nonceLen);
  final cipherText = ctAndTag.sublist(0, ctAndTag.length - _tagLen);
  final tagBytes   = ctAndTag.sublist(ctAndTag.length - _tagLen);

  final algorithm = AesGcm.with256bits();
  final key = await _deriveKey(password, salt);

  final secretBox = SecretBox(
    cipherText,
    nonce: nonce,
    mac: Mac(tagBytes),
  );

  final List<int> plaintextBytes;
  try {
    plaintextBytes = await algorithm.decrypt(secretBox, secretKey: key);
  } on SecretBoxAuthenticationError {
    throw const FormatException(
      'Decryption failed — wrong password or corrupted data.',
    );
  }
  return utf8.decode(plaintextBytes);
}

/// Convert raw bytes to a base64 string (no line wrapping) for transport.
String bytesToBase64(Uint8List bytes) => base64Encode(bytes);

/// Inverse of [bytesToBase64].
Uint8List base64ToBytes(String b64) => base64Decode(b64);
