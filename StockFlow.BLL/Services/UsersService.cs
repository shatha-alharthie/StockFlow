using StockFlow.DAL.Repositories;
using StockFlow.DAL.Models;
using StockFlow.BLL.Contracts;
using StockFlow.BLL.Security;
namespace StockFlow.BLL.Services;

public sealed class UsersService(IUsersRepository repository, PasswordCodec passwords)
{
    public Task<OperationResult> CreateAsync(string actor, string key, UserCreateRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Validate(request);
        var passwordHash = passwords.HashForOperation(request.Password, actor, key);
        return repository.UsersCreateAsync(actor, key, request.Name, request.Username, passwordHash, request.RoleName, ct);
    }

    public Task<OperationResult> SetActiveAsync(string actor, string key, string userPublicId, ActiveRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Id(userPublicId);
        Rules.Validate(request);
        return repository.UsersSetActiveAsync(actor, key, userPublicId, request.IsActive!.Value, ct);
    }

    public Task<OperationResult> SetWarehouseAsync(string actor, string key, string userPublicId, string warehousePublicId, AssignmentRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Id(userPublicId);
        Rules.Id(warehousePublicId);
        Rules.Validate(request);
        return repository.UserWarehousesSetAsync(actor, key, userPublicId, warehousePublicId, request.Assigned!.Value, ct);
    }
}
