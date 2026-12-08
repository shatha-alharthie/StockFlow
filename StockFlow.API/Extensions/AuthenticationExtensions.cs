using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using StockFlow.API.Security;
using StockFlow.BLL.Services;

namespace StockFlow.API.Extensions;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddStockFlowAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = new JwtSettings(configuration["Jwt:Issuer"] ?? "StockFlow",
            configuration["Jwt:Audience"] ?? "StockFlow.API", ConfigurationSecrets.ReadSecret(configuration, "Jwt:SigningKey"));
        services.AddSingleton(jwt);
        services.AddSingleton<IAccessTokenIssuer, JwtIssuer>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(jwt.Key),
                ValidateIssuer = true, ValidIssuer = jwt.Issuer, ValidateAudience = true, ValidAudience = jwt.Audience,
                ValidateLifetime = true, RequireExpirationTime = true, RequireSignedTokens = true,
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }, ClockSkew = TimeSpan.FromSeconds(15),
                NameClaimType = "sub", RoleClaimType = "role"
            };
        });
        services.AddAuthorization();
        return services;
    }
}
