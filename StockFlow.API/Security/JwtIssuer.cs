using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using StockFlow.BLL.Contracts;
using StockFlow.BLL.Services;
namespace StockFlow.API.Security;

public sealed record JwtSettings(string Issuer, string Audience, byte[] Key);
public sealed class JwtIssuer(JwtSettings settings) : IAccessTokenIssuer
{
    public AccessGrant Issue(string userPublicId, string role)
    {
        var now = DateTime.UtcNow; var expires = now.AddMinutes(10);
        var claims = new[] { new Claim(JwtRegisteredClaimNames.Sub, userPublicId), new Claim("role", role), new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")) };
        var token = new JwtSecurityToken(settings.Issuer, settings.Audience, claims, now, expires,
            new SigningCredentials(new SymmetricSecurityKey(settings.Key), SecurityAlgorithms.HmacSha256));
        return new(new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
