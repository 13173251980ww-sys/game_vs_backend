using game_vs_backend.Common.Responses;
using Microsoft.EntityFrameworkCore;

namespace game_vs_backend.Features.Wallet;

public class WalletService
{
    private readonly GameDbContext _db;

    public WalletService(GameDbContext db)
    {
        _db = db;
    }

    public async Task<ApiResponse<WalletResponse>> GetCoinsAsync(int accountId)
    {
        //查询金钱
        var wallet = await _db.Accounts
            .Where(account => account.Id == accountId)
            .Select(account => new WalletResponse
            {
                Coins = account.Coins
            })
            .SingleOrDefaultAsync();

        if (wallet is null)
        {
            return ApiResponse<WalletResponse>.Fail(ApiCode.Unauthorized);
        }

        return ApiResponse<WalletResponse>.Success(wallet);
    }

    public async Task<ApiResponse<WalletResponse>> AddCoinsAsync(int accountId)
    {
        const int coinsToGrant = 100;
        var updatedAtUtc = DateTime.UtcNow;

        //增加余额
        var updatedRows = await _db.Accounts
            .Where(account => account.Id == accountId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(account => account.Coins, account => account.Coins + coinsToGrant)
                .SetProperty(account => account.UpdatedAtUtc, updatedAtUtc));

        if (updatedRows == 0)
        {
            return ApiResponse<WalletResponse>.Fail(ApiCode.Unauthorized);
        }

        return await GetCoinsAsync(accountId);
    }
}
