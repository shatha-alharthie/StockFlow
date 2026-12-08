using StockFlow.BLL.Contracts;
using StockFlow.BLL.Security;
using StockFlow.DAL.Repositories;
namespace StockFlow.BLL.Services;

public interface IAccessTokenIssuer
{
    AccessGrant Issue(string userPublicId, string role);
}

public sealed class AuthService(IAuthRepository repository, IAccessTokenIssuer issuer)
{
    private static readonly string DummyHash = PasswordCodec.HashRandom("not-a-real-account-password");

    public async Task<TokenResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        Rules.Validate(request);
        var credentials = await repository.AuthGetCredentialsAsync(request.Username, ct);
        var verified = PasswordCodec.Verify(request.Password, credentials?.PasswordHash ?? DummyHash);
        if (!verified || credentials is null) throw new UnauthorizedAccessException("Invalid credentials.");
        var refresh = RefreshTokens.Generate(); var expires = DateTime.UtcNow.AddDays(7).AddMinutes(-1);
        await repository.AuthCreateSessionAsync(credentials.PublicID, RefreshTokens.Hash(refresh), expires, ct);
        return Build(credentials.PublicID, credentials.Role, refresh, expires);
    }

    public async Task<TokenResponse> RefreshAsync(RefreshRequest request, CancellationToken ct)
    {
        Rules.Validate(request);
        var refresh = RefreshTokens.Generate(); var expires = DateTime.UtcNow.AddDays(7).AddMinutes(-1);
        var identity = await repository.AuthRotateSessionAsync(RefreshTokens.Hash(request.RefreshToken), RefreshTokens.Hash(refresh), expires, ct);
        return Build(identity.UserPublicID, identity.Role, refresh, expires);
    }

    public async Task LogoutAsync(string actor, RefreshRequest request, CancellationToken ct)
    {
        Rules.Id(actor); Rules.Validate(request);
        await repository.AuthRevokeSessionAsync(actor, RefreshTokens.Hash(request.RefreshToken), ct);
    }

    private TokenResponse Build(string id, string role, string refresh, DateTime expires)
    {
        var access = issuer.Issue(id, role);
        return new(access.Token, access.ExpiresAtUtc, refresh, expires, id, role);
    }
}
