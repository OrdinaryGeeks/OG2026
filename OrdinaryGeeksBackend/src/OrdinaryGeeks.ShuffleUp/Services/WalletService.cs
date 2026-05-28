using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.ShuffleUp.Domain;
using OrdinaryGeeks.ShuffleUp.Persistence;

namespace OrdinaryGeeks.ShuffleUp.Services;

/// <summary>Reads and mutates a player's chip balance. Scoped (owns a DbContext);
/// the registry resolves it inside a short-lived scope for escrow / payout.</summary>
public class WalletService
{
    private readonly ShuffleUpDbContext _db;

    public WalletService(ShuffleUpDbContext db) => _db = db;

    public async Task<PlayerWallet> EnsureAsync(string userId, CancellationToken ct = default)
    {
        var wallet = await _db.Wallets.FirstOrDefaultAsync(x => x.UserId == userId, ct);
        if (wallet is null)
        {
            wallet = new PlayerWallet
            {
                UserId = userId,
                Chips = PlayerWallet.StartingChips,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };
            _db.Wallets.Add(wallet);
            await _db.SaveChangesAsync(ct);
        }
        return wallet;
    }

    public async Task<int> GetChipsAsync(string userId, CancellationToken ct = default)
        => (await EnsureAsync(userId, ct)).Chips;

    /// <summary>Deducts <paramref name="amount"/> if affordable. Returns false (no
    /// change) when the balance is too low.</summary>
    public async Task<bool> TryDebitAsync(string userId, int amount, CancellationToken ct = default)
    {
        var wallet = await EnsureAsync(userId, ct);
        if (wallet.Chips < amount) return false;
        wallet.Chips -= amount;
        wallet.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>Adds chips and returns the new balance.</summary>
    public async Task<int> CreditAsync(string userId, int amount, CancellationToken ct = default)
    {
        var wallet = await EnsureAsync(userId, ct);
        wallet.Chips += amount;
        wallet.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return wallet.Chips;
    }
}
