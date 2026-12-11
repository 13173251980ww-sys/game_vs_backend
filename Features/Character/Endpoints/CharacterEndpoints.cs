using game_vs_backend.Common.Authentication;

namespace game_vs_backend.Features.Character;

/// <summary>
/// 注册角色数据查询接口。
/// </summary>
public static class CharacterEndpoints
{
    /// <summary>
    /// 注册角色数据 HTTP 路由。
    /// </summary>
    public static void MapCharacterEndpoints(this WebApplication app)
    {
        app.MapGet("/api/characters/owned", GetOwnedCharacters).RequireAuthorization();

        app.MapGet("/api/characters/count", GetCharacterCount).RequireAuthorization();
    }

    /// <summary>
    /// 查询当前用户持有的角色。
    /// </summary>
    private static async Task<IResult> GetOwnedCharacters(
        CurrentUser currentUser,
        CharacterService characterService)
    {
        var response = await characterService.GetOwnedCharactersAsync(currentUser.AccountId);

        return Results.Ok(response);
    }

    /// <summary>
    /// 查询当前用户的角色数量。
    /// </summary>
    private static async Task<IResult> GetCharacterCount(
        CurrentUser currentUser,
        CharacterService characterService)
    {
        var response = await characterService.GetCharacterCountAsync(currentUser.AccountId);

        return Results.Ok(response);
    }
}
