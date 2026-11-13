using game_vs_backend.Common.Responses;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace game_vs_backend.Features.Auth;

public static class AuthEndPoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/api/auth/register", Register);
    }
    
    private static async Task<IResult> Register(RegisterRequest request,GameDbContext db)
    {
        var username = request.Username?.Trim();
        var password = request.Password;
        
        //用户名长度必须在1到8之间
        if (string.IsNullOrEmpty(username) || password.Length > 8 )
        {
            return Results.BadRequest(ApiResponse<RegisterResponse>.Fail(ApiCode.InvalidUsername));
        }
        
        //密码长度必须在15到20之间
        if (string.IsNullOrEmpty(password) || password.Length < 15 || password.Length > 20)
        {
            return Results.BadRequest(ApiResponse<RegisterResponse>.Fail(ApiCode.InvalidPassword));
        }
        
        //检查用户名是否已存在
        var usernameExists = await db.Accounts.AnyAsync(account => account.Username == username);
        
        if (usernameExists)
        {
            return Results.Conflict(ApiResponse<RegisterResponse>.Fail(ApiCode.UsernameAlreadyExists));
        }
        
        //密码做哈希加密后存入
        var account = new Account() { Username = username};
        var passwordHasher = new PasswordHasher<Account>();
        account.PasswordHash = passwordHasher.HashPassword(account, password);
        
        //通过数据库唯一索引用户名，如果用户名重复就抛出移除
        db.Accounts.Add(account);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is MySqlException mysqlException &&
            mysqlException.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new DuplicateUsernameException(ex);
        }
        
        //保存成功，返回账号ID和用户名
        return Results.Json(ApiResponse<RegisterResponse>.Success(
            new RegisterResponse{Id = account.Id, Username = account.Username}),
            statusCode: StatusCodes.Status201Created
        );
    }
}