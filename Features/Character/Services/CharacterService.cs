using game_vs_backend.Common.Responses;
using Microsoft.EntityFrameworkCore;

namespace game_vs_backend.Features.Character;

public class CharacterService
{
    private readonly GameDbContext _db;

    public CharacterService(GameDbContext db)
    {
        _db = db;
    }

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
