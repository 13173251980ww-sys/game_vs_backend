using game_vs_backend.Common.Contracts;
using Microsoft.EntityFrameworkCore;

namespace game_vs_backend.Features.Character;

/// <summary>
/// 查询玩家已拥有的角色及其数量。
/// </summary>
public class CharacterService
{
    private readonly GameDbContext _db;

    public CharacterService(GameDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// 查询指定账号拥有的角色和数量。
    /// </summary>
    public async Task<ApiResponse<OwnedCharactersResponse>> GetOwnedCharactersAsync(int accountId)
    {
        //获取账号拥有的角色及数量
        var characters = await _db.PlayerCharacters
            .Where(character => character.AccountId == accountId)
            .OrderBy(character => character.CharacterId)
            .Select(character => new OwnedCharacterItem
            {
                CharacterId = character.CharacterId,
                Quantity = character.Quantity
            })
            .ToArrayAsync();

        return ApiResponse<OwnedCharactersResponse>.Success(
            new OwnedCharactersResponse { Characters = characters });
    }

    /// <summary>
    /// 查询指定账号的角色数量信息。
    /// </summary>
    public async Task<ApiResponse<CharacterCountResponse>> GetCharacterCountAsync(int accountId)
    {
        //获取卡池数量
        var count = await _db.PlayerCharacters
            .Where(character => character.AccountId == accountId)
            .GroupBy(character => character.AccountId)
            .Select(group => new CharacterCountResponse
            {
                DistinctCount = group.Count(),
                TotalQuantity = group.Sum(character => character.Quantity)
            })
            .SingleOrDefaultAsync();

        return ApiResponse<CharacterCountResponse>.Success(
            count ?? new CharacterCountResponse());
    }
}
