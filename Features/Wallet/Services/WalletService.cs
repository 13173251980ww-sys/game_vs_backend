using game_vs_backend.Common.Contracts;
using Microsoft.EntityFrameworkCore;

namespace game_vs_backend.Features.Wallet;

/// <summary>
/// 处理账号金币余额相关业务。
/// </summary>
public class WalletService
{
    private readonly GameDbContext _db;

    public WalletService(GameDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// 查询账号当前金币余额。
    /// </summary>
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

    /// <summary>
    /// 为账号增加金币并返回余额。
    /// </summary>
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
