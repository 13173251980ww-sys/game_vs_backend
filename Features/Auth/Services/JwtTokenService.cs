using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace game_vs_backend.Features.Auth;

/// <summary>
/// 根据账号信息签发 JWT 访问令牌。
/// </summary>
public class JwtTokenService
{
    private readonly IConfiguration _configuration;
    
    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    /// <summary>
    /// 根据账号信息和配置签发带有效期的 JWT。
    /// </summary>
    public string CreateToken(Account account)
    {
        var signingKeyBase64 = _configuration["Jwt:SigningKey"]
                               ?? throw new InvalidOperationException("缺少 Jwt:SigningKey 配置");

        var signingKey = new SymmetricSecurityKey(
            Convert.FromBase64String(signingKeyBase64));

        var credentials = new SigningCredentials(
            signingKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(
                JwtRegisteredClaimNames.Sub,
                account.Id.ToString(CultureInfo.InvariantCulture))
        };

        var expiresMinutes = _configuration.GetValue<int>("Jwt:ExpiresMinutes");
        
        //token令牌，包括签发方，接收方，账号ID,过期时间，签名
        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiresMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
