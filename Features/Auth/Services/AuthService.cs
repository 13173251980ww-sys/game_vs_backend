using game_vs_backend.Common.Responses;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace game_vs_backend.Features.Auth;

public class AuthService
{
    private readonly GameDbContext _db;
    private readonly JwtTokenService _jwtTokenService;

    public AuthService(GameDbContext db, JwtTokenService jwtTokenService)
    {
        _db = db;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<ApiResponse<RegisterResponse>> RegisterAsync(RegisterRequest request)
    {
        var username = request.Username?.Trim();
        var password = request.Password;

        //用户名长度必须在 1 到 8 之间
        if (string.IsNullOrEmpty(username) || username.Length > 8)
            return ApiResponse<RegisterResponse>.Fail(ApiCode.InvalidUsername);

        //密码长度必须在 15到 20 之间
        if (string.IsNullOrEmpty(password) || password.Length < 15 || password.Length > 20)
            return ApiResponse<RegisterResponse>.Fail(ApiCode.InvalidPassword);

        var usernameExists = await _db.Accounts.AnyAsync(account => account.Username == username);

        if (usernameExists)
            return ApiResponse<RegisterResponse>.Fail(ApiCode.UsernameAlreadyExists);

        var account = new Account { Username = username };
        var passwordHasher = new PasswordHasher<Account>();
        account.PasswordHash = passwordHasher.HashPassword(account, password);

        //唯一索引处理并发注册造成的用户名重复
        _db.Accounts.Add(account);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is MySqlException mysqlException &&
            mysqlException.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new DuplicateUsernameException(ex);
        }

        return ApiResponse<RegisterResponse>.Success(new RegisterResponse
        {
            Id = account.Id,
            Username = account.Username
        });
    }

    public async Task<ApiResponse<LoginResponse>> LoginAsync(LoginRequest request)
    {
        var username = request.Username?.Trim();
        var password = request.Password;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            return ApiResponse<LoginResponse>.Fail(ApiCode.InvalidCredentials);

        var account = await _db.Accounts.SingleOrDefaultAsync(a => a.Username == username);

        if (account is null)
            return ApiResponse<LoginResponse>.Fail(ApiCode.InvalidCredentials);

        var passwordHasher = new PasswordHasher<Account>();
        var result = passwordHasher.VerifyHashedPassword(account, account.PasswordHash, password);

        if (result == PasswordVerificationResult.Failed)
            return ApiResponse<LoginResponse>.Fail(ApiCode.InvalidCredentials);

        return ApiResponse<LoginResponse>.Success(new LoginResponse
        {
            Id = account.Id,
            Username = account.Username,
            AccessToken = _jwtTokenService.CreateToken(account)
        });
    }
}
