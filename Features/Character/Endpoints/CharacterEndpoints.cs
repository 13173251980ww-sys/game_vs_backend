using game_vs_backend.Common.Authentication;

namespace game_vs_backend.Features.Character;

public static class CharacterEndpoints
{
    public static void MapCharacterEndpoints(this WebApplication app)
    {
        app.MapGet("/api/characters/owned", GetOwnedCharacters).RequireAuthorization();

        app.MapGet("/api/characters/count", GetCharacterCount).RequireAuthorization();
    }

    private static async Task<IResult> GetOwnedCharacters(
        CurrentUser currentUser,
        CharacterService characterService)
    {
        var response = await characterService.GetOwnedCharactersAsync(currentUser.AccountId);

        return Results.Ok(response);
    }

    private static async Task<IResult> GetCharacterCount(
        CurrentUser currentUser,
        CharacterService characterService)
    {
        var response = await characterService.GetCharacterCountAsync(currentUser.AccountId);

        return Results.Ok(response);
    }
}
