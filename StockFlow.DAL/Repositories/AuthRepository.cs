using StockFlow.DAL.Models;
namespace StockFlow.DAL.Repositories;

public interface IAuthRepository
{
    Task<Credentials?> AuthGetCredentialsAsync(string username, CancellationToken ct);
    Task AuthCreateSessionAsync(string userPublicID, string tokenHash, DateTime expiresAt, CancellationToken ct);
    Task<SessionIdentity> AuthRotateSessionAsync(string oldTokenHash, string newTokenHash, DateTime newExpiresAt, CancellationToken ct);
    Task AuthRevokeSessionAsync(string userPublicID, string tokenHash, CancellationToken ct);
}

public sealed class AuthRepository(SqlExecutor sql) : IAuthRepository
{
    public Task<Credentials?> AuthGetCredentialsAsync(string username, CancellationToken ct) =>
        sql.QueryAsync<Credentials?>("api.SP_Auth_GetCredentials", async (r, token) => await r.ReadAsync(token) ? ResultMapper.Credentials(r) : null, ct,
            SqlArgs.N("@Username", username, 100));

    public Task AuthCreateSessionAsync(string userPublicID, string tokenHash, DateTime expiresAt, CancellationToken ct) =>
        sql.ExecuteAsync("api.SP_Auth_CreateSession", ct,
            SqlArgs.V("@UserPublicID", userPublicID, 32),
            SqlArgs.C("@TokenHash", tokenHash, 64),
            SqlArgs.T("@ExpiresAt", expiresAt));

    public Task<SessionIdentity> AuthRotateSessionAsync(string oldTokenHash, string newTokenHash, DateTime newExpiresAt, CancellationToken ct) =>
        sql.QueryAsync<SessionIdentity>("api.SP_Auth_RotateSession", (r, token) => SqlRead.One(r, ResultMapper.SessionIdentity, token), ct,
            SqlArgs.C("@OldTokenHash", oldTokenHash, 64),
            SqlArgs.C("@NewTokenHash", newTokenHash, 64),
            SqlArgs.T("@NewExpiresAt", newExpiresAt));

    public Task AuthRevokeSessionAsync(string userPublicID, string tokenHash, CancellationToken ct) =>
        sql.ExecuteAsync("api.SP_Auth_RevokeSession", ct,
            SqlArgs.V("@UserPublicID", userPublicID, 32),
            SqlArgs.C("@TokenHash", tokenHash, 64));
}
