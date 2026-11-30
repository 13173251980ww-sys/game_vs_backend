using game_vs_backend.Common.Contracts;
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

    public async Task<ApiResponse<ChangePasswordResponse>> ChangePasswordAsync(
        ChangePasswordRequest request,
        int accountId,
        CancellationToken cancellationToken = default)
    {
        // 保留密码原文，不对密码执行 Trim。
        var oldPassword = request.OldPassword;
        var newPassword = request.NewPassword;

        if (string.IsNullOrEmpty(oldPassword))
            return ApiResponse<ChangePasswordResponse>.Fail(ApiCode.IncorrectOldPassword);

        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 15 || newPassword.Length > 20)
            return ApiResponse<ChangePasswordResponse>.Fail(ApiCode.InvalidPassword);

        var account = await _db.Accounts
            .AsNoTracking()
            .SingleOrDefaultAsync(account => account.Id == accountId, cancellationToken);

        if (account is null)
            return ApiResponse<ChangePasswordResponse>.Fail(ApiCode.Unauthorized);

        var passwordHasher = new PasswordHasher<Account>();
        var verification = passwordHasher.VerifyHashedPassword(
            account, account.PasswordHash, oldPassword);

        if (verification == PasswordVerificationResult.Failed)
            return ApiResponse<ChangePasswordResponse>.Fail(ApiCode.IncorrectOldPassword);

        if (string.Equals(oldPassword, newPassword, StringComparison.Ordinal))
            return ApiResponse<ChangePasswordResponse>.Fail(ApiCode.PasswordUnchanged);

        var originalHash = account.PasswordHash;
        var newHash = passwordHasher.HashPassword(account, newPassword);
        var updatedAtUtc = DateTime.UtcNow;

        // ExecuteUpdateAsync 不经过保存拦截器，因此在此填充更新时间。
        // 同时匹配原哈希，防止并发修改覆盖已经更新的密码。
        int updatedRows = await _db.Accounts
            .Where(account => account.Id == accountId && account.PasswordHash == originalHash)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(account => account.PasswordHash, newHash)
                .SetProperty(account => account.UpdatedAtUtc, updatedAtUtc), cancellationToken);

        if (updatedRows == 0)
            return ApiResponse<ChangePasswordResponse>.Fail(ApiCode.PasswordChangeConflict);

        return ApiResponse<ChangePasswordResponse>.Success(new ChangePasswordResponse
        {
            Changed = true
        });
    }

    public async Task<ApiResponse<BattleRecordResponse>> GetBattleRecordAsync(
        int accountId, CancellationToken cancellationToken)
    {
        var record = await _db.Accounts
            .Where(account => account.Id == accountId)
            .Select(account => new BattleRecordResponse
            {
                WinCount = account.WinCount,
                LossCount = account.LossCount
            })
            .SingleOrDefaultAsync(cancellationToken);

        return record is null
            ? ApiResponse<BattleRecordResponse>.Fail(ApiCode.Unauthorized)
            : ApiResponse<BattleRecordResponse>.Success(record);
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
