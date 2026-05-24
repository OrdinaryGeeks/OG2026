using System.Security.Cryptography;
using System.Text;

namespace OrdinaryGeeks.ImportantDocs.Crypto;

/// <summary>
/// Encrypts document bytes with a per-document AES-GCM data-encryption key
/// (DEK). The DEK itself is wrapped:
///   * when the user sets a password: AES-GCM with KEK = PBKDF2(password, salt)
///   * otherwise: AES-GCM with the server master key (loaded from config)
/// Master-key wrapping isn't end-to-end secrecy — it provides at-rest defence
/// in depth (an attacker who gets only the DB row or only the R2 object still
/// can't read the document). Per-doc password wrapping additionally keeps the
/// content unreadable even to anyone who has the master key.
/// </summary>
public sealed class DocumentCipher
{
    public const int DefaultKdfIterations = 200_000;
    private const int DekSize = 32;   // AES-256
    private const int NonceSize = 12; // GCM
    private const int TagSize = 16;   // GCM
    private const int SaltSize = 16;

    private readonly byte[] _masterKey;

    public DocumentCipher(DocumentCipherOptions opt)
    {
        if (string.IsNullOrWhiteSpace(opt.MasterKey))
            throw new InvalidOperationException("ImportantDocs:MasterKey is not configured.");
        // Master key supplied as base64 (preferred) or as raw text. Either way
        // we hash down to 32 bytes so length/encoding doesn't matter for callers.
        byte[] raw;
        try
        {
            raw = Convert.FromBase64String(opt.MasterKey);
        }
        catch (FormatException)
        {
            raw = Encoding.UTF8.GetBytes(opt.MasterKey);
        }
        _masterKey = SHA256.HashData(raw);
    }

    /// <summary>Result of encrypting a document — caller persists every field.</summary>
    public sealed record EncryptResult(
        byte[] Ciphertext,
        byte[] ContentNonce,
        byte[] WrappedDek,
        byte[] WrapNonce,
        byte[]? KdfSalt,
        int KdfIterations,
        byte[]? PasswordVerifier);

    /// <summary>Encrypt plaintext and wrap the DEK. <paramref name="password"/>
    /// is optional — null/empty means "wrap with master key".</summary>
    public EncryptResult Encrypt(ReadOnlySpan<byte> plaintext, string? password)
    {
        Span<byte> dek = stackalloc byte[DekSize];
        RandomNumberGenerator.Fill(dek);

        // Encrypt the bytes with the DEK.
        var contentNonce = RandomNumberGenerator.GetBytes(NonceSize);
        var ciphertext = new byte[plaintext.Length + TagSize];
        using (var aes = new AesGcm(dek, TagSize))
        {
            var ctBody = ciphertext.AsSpan(0, plaintext.Length);
            var ctTag = ciphertext.AsSpan(plaintext.Length, TagSize);
            aes.Encrypt(contentNonce, plaintext, ctBody, ctTag);
        }

        // Wrap the DEK with KEK derived from password OR master key.
        var wrapNonce = RandomNumberGenerator.GetBytes(NonceSize);
        byte[] kek;
        byte[]? salt = null;
        byte[]? verifier = null;
        int iterations = DefaultKdfIterations;

        if (!string.IsNullOrEmpty(password))
        {
            salt = RandomNumberGenerator.GetBytes(SaltSize);
            kek = DeriveKek(password, salt, iterations);
            verifier = DeriveVerifier(password, salt, iterations);
        }
        else
        {
            kek = _masterKey;
        }

        var wrappedDek = new byte[DekSize + TagSize];
        using (var wrap = new AesGcm(kek, TagSize))
        {
            var wb = wrappedDek.AsSpan(0, DekSize);
            var wt = wrappedDek.AsSpan(DekSize, TagSize);
            wrap.Encrypt(wrapNonce, dek, wb, wt);
        }

        // The DEK leaves scope; the wrapped copy is the only persisted form.
        CryptographicOperations.ZeroMemory(dek);
        if (!ReferenceEquals(kek, _masterKey)) CryptographicOperations.ZeroMemory(kek);

        return new EncryptResult(ciphertext, contentNonce, wrappedDek, wrapNonce, salt, iterations, verifier);
    }

    /// <summary>Decrypt ciphertext using the per-document fields and (if the
    /// doc is password-protected) the supplied password. Throws
    /// <see cref="CryptographicException"/> on wrong password or tampered bytes.</summary>
    public byte[] Decrypt(
        ReadOnlySpan<byte> ciphertext,
        byte[] contentNonce,
        byte[] wrappedDek,
        byte[] wrapNonce,
        byte[]? kdfSalt,
        int kdfIterations,
        string? password)
    {
        byte[] kek;
        if (kdfSalt is not null)
        {
            if (string.IsNullOrEmpty(password))
                throw new CryptographicException("Password required to decrypt this document.");
            kek = DeriveKek(password, kdfSalt, kdfIterations);
        }
        else
        {
            kek = _masterKey;
        }

        var dek = new byte[DekSize];
        try
        {
            using (var unwrap = new AesGcm(kek, TagSize))
            {
                var wb = wrappedDek.AsSpan(0, DekSize);
                var wt = wrappedDek.AsSpan(DekSize, TagSize);
                unwrap.Decrypt(wrapNonce, wb, wt, dek);
            }

            var plaintext = new byte[ciphertext.Length - TagSize];
            using (var aes = new AesGcm(dek, TagSize))
            {
                var ctBody = ciphertext.Slice(0, plaintext.Length);
                var ctTag = ciphertext.Slice(plaintext.Length, TagSize);
                aes.Decrypt(contentNonce, ctBody, ctTag, plaintext);
            }
            return plaintext;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dek);
            if (!ReferenceEquals(kek, _masterKey)) CryptographicOperations.ZeroMemory(kek);
        }
    }

    /// <summary>Constant-time check of a password against a stored verifier.</summary>
    public bool VerifyPassword(string password, byte[] salt, int iterations, byte[] expectedVerifier)
    {
        var actual = DeriveVerifier(password, salt, iterations);
        return CryptographicOperations.FixedTimeEquals(actual, expectedVerifier);
    }

    private static byte[] DeriveKek(string password, byte[] salt, int iterations)
    {
        // "kek" domain string keeps the KEK distinct from the verifier even
        // though both come from the same password+salt+iterations.
        var input = Encoding.UTF8.GetBytes("kek:" + password);
        return Rfc2898DeriveBytes.Pbkdf2(input, salt, iterations, HashAlgorithmName.SHA256, DekSize);
    }

    private static byte[] DeriveVerifier(string password, byte[] salt, int iterations)
    {
        var input = Encoding.UTF8.GetBytes("verifier:" + password);
        return Rfc2898DeriveBytes.Pbkdf2(input, salt, iterations, HashAlgorithmName.SHA256, 32);
    }
}

public sealed class DocumentCipherOptions
{
    /// <summary>Base64-encoded 32+ bytes preferred; raw text accepted (will be
    /// hashed). Required — module registration throws if missing.</summary>
    public string MasterKey { get; set; } = "";
}
