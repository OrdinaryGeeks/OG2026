using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace OrdinaryGeeks.Budget.Services;

/// <summary>
/// Bound to configuration key <c>Budget:ServerEncryption</c>.
/// </summary>
public class BudgetServerEncryptionOptions
{
    /// <summary>Base64-encoded 32-byte AES-256 key.</summary>
    public string Base64Key { get; set; } = string.Empty;
}

/// <summary>
/// Server-side AES-256-GCM. Adds a defense-in-depth wrapper around the
/// already-client-encrypted payload before storing in the database.
///
/// Storage layout for each blob: <c>[12-byte nonce][16-byte tag][ciphertext]</c>.
///
/// Independent of any other section's server encryption — each section that
/// stores sensitive blobs SHOULD use its own key under its own config section.
/// </summary>
public class BudgetServerEncryption
{
    private readonly byte[] _key;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public BudgetServerEncryption(IOptions<BudgetServerEncryptionOptions> opts)
    {
        var b64 = opts.Value.Base64Key;
        if (string.IsNullOrWhiteSpace(b64))
            throw new InvalidOperationException(
                "Budget:ServerEncryption:Base64Key is not configured. " +
                "Generate one with: dd if=/dev/urandom bs=32 count=1 2>/dev/null | base64");

        byte[] key;
        try { key = Convert.FromBase64String(b64); }
        catch (FormatException) { throw new InvalidOperationException("Budget:ServerEncryption:Base64Key is not valid base64."); }

        if (key.Length != 32)
            throw new InvalidOperationException("Budget:ServerEncryption:Base64Key must decode to 32 bytes.");

        _key = key;
    }

    public byte[] Encrypt(byte[] plaintext)
    {
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(nonce, plaintext, ciphertext, tag);

        var result = new byte[NonceSize + TagSize + ciphertext.Length];
        Buffer.BlockCopy(nonce,      0, result, 0,                   NonceSize);
        Buffer.BlockCopy(tag,        0, result, NonceSize,           TagSize);
        Buffer.BlockCopy(ciphertext, 0, result, NonceSize + TagSize, ciphertext.Length);
        return result;
    }

    public byte[] Decrypt(byte[] payload)
    {
        if (payload.Length < NonceSize + TagSize)
            throw new CryptographicException("Payload too short.");

        var nonce      = new byte[NonceSize];
        var tag        = new byte[TagSize];
        var ciphertext = new byte[payload.Length - NonceSize - TagSize];

        Buffer.BlockCopy(payload, 0,                   nonce,      0, NonceSize);
        Buffer.BlockCopy(payload, NonceSize,           tag,        0, TagSize);
        Buffer.BlockCopy(payload, NonceSize + TagSize, ciphertext, 0, ciphertext.Length);

        var plaintext = new byte[ciphertext.Length];
        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(nonce, ciphertext, tag, plaintext);
        return plaintext;
    }
}
