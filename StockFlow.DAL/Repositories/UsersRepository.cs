using StockFlow.DAL.Models;
namespace StockFlow.DAL.Repositories;

public interface IUsersRepository
{
    Task<OperationResult> UsersCreateAsync(string actorPublicID, string operationReference, string name, string username, string passwordHash, string roleName, CancellationToken ct);
    Task<OperationResult> UsersSetActiveAsync(string actorPublicID, string operationReference, string userPublicID, bool isActive, CancellationToken ct);
    Task<OperationResult> UserWarehousesSetAsync(string actorPublicID, string operationReference, string userPublicID, string warehousePublicID, bool assigned, CancellationToken ct);
}

public sealed class UsersRepository(SqlExecutor sql) : IUsersRepository
{
    public Task<OperationResult> UsersCreateAsync(string actorPublicID, string operationReference, string name, string username, string passwordHash, string roleName, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Users_Create", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.N("@Name", name, 150),
            SqlArgs.N("@Username", username, 100),
            SqlArgs.V("@PasswordHash", passwordHash, 255),
            SqlArgs.V("@RoleName", roleName, 30));

    public Task<OperationResult> UsersSetActiveAsync(string actorPublicID, string operationReference, string userPublicID, bool isActive, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Users_SetActive", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@UserPublicID", userPublicID, 32),
            SqlArgs.B("@IsActive", isActive));

    public Task<OperationResult> UserWarehousesSetAsync(string actorPublicID, string operationReference, string userPublicID, string warehousePublicID, bool assigned, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_UserWarehouses_Set", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@UserPublicID", userPublicID, 32),
            SqlArgs.V("@WarehousePublicID", warehousePublicID, 32),
            SqlArgs.B("@Assigned", assigned));
}
