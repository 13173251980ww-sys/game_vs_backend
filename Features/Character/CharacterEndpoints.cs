using System.Security.Claims;
using game_vs_backend.Common.Responses;
using Microsoft.EntityFrameworkCore;

namespace game_vs_backend.Features.Character;

public static class CharacterEndpoints
{
    public static void MapCharacterEndpoints(this WebApplication app)
    {
        app.MapGet("/api/characters/owned", GetOwnedCharacters).RequireAuthorization();
        
        app.MapGet("/api/characters/count", GetCharacterCount)
            .RequireAuthorization();
    }
    
    private static async Task<IResult> GetOwnedCharacters(ClaimsPrincipal user, GameDbContext db)
    {
        //从JWT令牌中取出账号ID
        if (!int.TryParse(user.FindFirst("sub")?.Value, out var accountId))
        {
            return Results.Ok(
                ApiResponse<OwnedCharactersResponse>.Fail(ApiCode.Unauthorized));
        }
        
        //获取账号拥有的角色及数量
        var characters = await db.PlayerCharacters
            .Where(character => character.AccountId == accountId)
            .OrderBy(character => character.CharacterId)
            .Select(character => new OwnedCharacterItem
            {
                CharacterId = character.CharacterId,
                Quantity = character.Quantity
            })
            .ToArrayAsync();

        return Results.Ok(
            ApiResponse<OwnedCharactersResponse>.Success(
                new OwnedCharactersResponse { Characters = characters }));
    }
    
    private static async Task<IResult> GetCharacterCount(
        ClaimsPrincipal user,
        GameDbContext db)
    {
        //从JWT令牌中取出账号ID
        if (!int.TryParse(user.FindFirst("sub")?.Value, out var accountId))
        {
            return Results.Ok(
                ApiResponse<CharacterCountResponse>.Fail(ApiCode.Unauthorized));
        }
        
        //获取卡池数量
        var count = await db.PlayerCharacters
            .Where(character => character.AccountId == accountId)
            .GroupBy(character => character.AccountId)
            .Select(group => new CharacterCountResponse
            {
                DistinctCount = group.Count(),
                TotalQuantity = group.Sum(character => character.Quantity)
            })
            .SingleOrDefaultAsync();

        return Results.Ok(
            ApiResponse<CharacterCountResponse>.Success(
                count ?? new CharacterCountResponse()));
    }
}