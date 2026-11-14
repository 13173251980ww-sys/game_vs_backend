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
        app.MapPost("/api/auth/login", Login);
    }
    
    private static async Task<IResult> Register(RegisterRequest request,GameDbContext db)
    {
        var username = request.Username?.Trim();
        var password = request.Password;
        
        //用户名长度必须在1到8之间
        if (string.IsNullOrEmpty(username) || username.Length > 8 )
            return Results.Ok(ApiResponse<RegisterResponse>.Fail(ApiCode.InvalidUsername));
        
        //密码长度必须在15到20之间
        if (string.IsNullOrEmpty(password) || password.Length < 15 || password.Length > 20)
            return Results.Ok(ApiResponse<RegisterResponse>.Fail(ApiCode.InvalidPassword));
        
        //检查用户名是否已存在
        var usernameExists = await db.Accounts.AnyAsync(account => account.Username == username);
        
        if (usernameExists)
            return Results.Ok(ApiResponse<RegisterResponse>.Fail(ApiCode.UsernameAlreadyExists));
        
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
    
    private static async Task<IResult> Login(LoginRequest request, GameDbContext db,JwtTokenService jwtTokenService)
    {
        var username = request.Username?.Trim();
        var password = request.Password;
        
        //检查用户名账号或密码是否为空
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            return Results.Ok(ApiResponse<object>.Fail(ApiCode.InvalidCredentials));
        
        var account = await db.Accounts.SingleOrDefaultAsync(a => a.Username == username);
        
        //检查数据库里是否能查找账号
        if (account is null)
            return Results.Ok(ApiResponse<object>.Fail(ApiCode.InvalidCredentials));
        
        //验证密码是否正确
        var passwordHasher = new PasswordHasher<Account>();
        var result = passwordHasher.VerifyHashedPassword(
            account,
            account.PasswordHash,
            password);
        
        if (result == PasswordVerificationResult.Failed)
        {
            return Results.Ok(ApiResponse<object>.Fail(ApiCode.InvalidCredentials));
        }
        
        //登录成功，返回账号ID和用户名，token身份令牌
        return Results.Ok(
            ApiResponse<LoginResponse>.Success(new LoginResponse
            {
                Id = account.Id,
                Username = account.Username,
                AccessToken = jwtTokenService.CreateToken(account)
        }));
    }
}