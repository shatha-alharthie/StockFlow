using StockFlow.DAL.Repositories;
using StockFlow.DAL.Models;
using StockFlow.BLL.Contracts;
namespace StockFlow.BLL.Services;

public sealed class InventoryService(IInventoryRepository repository)
{
    public Task<OperationResult> MoveAsync(string actor, string key, MoveRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Validate(request);
        return repository.InventoryMoveAsync(actor, key, request.WarehousePublicId, request.ProductPublicId, request.MovementType, request.Quantity, request.Reason, ct);
    }

    public Task<OperationResult> SoftDeleteAsync(string actor, string key, string inventoryPublicId, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Id(inventoryPublicId);
        return repository.InventorySoftDeleteAsync(actor, key, inventoryPublicId, ct);
    }

    public Task<IReadOnlyList<InventoryRow>> ListAsync(string actor, string? warehousePublicId, string? productPublicId, int offset, int pageSize, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.OptionalId(warehousePublicId); Rules.OptionalId(productPublicId); Rules.Page(offset, pageSize);
        return repository.InventoryListAsync(actor, warehousePublicId, productPublicId, offset, pageSize, ct);
    }

    public Task<IReadOnlyList<MovementRow>> MovementsAsync(string actor, string? warehousePublicId, string? productPublicId, DateTimeOffset? fromUtc, DateTimeOffset? toUtc, int offset, int pageSize, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.OptionalId(warehousePublicId); Rules.OptionalId(productPublicId); Rules.Page(offset, pageSize); Rules.DateRange(fromUtc, toUtc);
        return repository.InventoryMovementsListAsync(actor, warehousePublicId, productPublicId, fromUtc?.UtcDateTime, toUtc?.UtcDateTime, offset, pageSize, ct);
    }
}
