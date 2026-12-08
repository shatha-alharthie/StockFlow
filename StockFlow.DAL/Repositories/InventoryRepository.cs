using StockFlow.DAL.Models;
namespace StockFlow.DAL.Repositories;

public interface IInventoryRepository
{
    Task<OperationResult> InventoryMoveAsync(string actorPublicID, string operationReference, string warehousePublicID, string productPublicID, string movementType, int quantity, string reason, CancellationToken ct);
    Task<OperationResult> InventorySoftDeleteAsync(string actorPublicID, string operationReference, string inventoryPublicID, CancellationToken ct);
    Task<IReadOnlyList<InventoryRow>> InventoryListAsync(string actorPublicID, string? warehousePublicID, string? productPublicID, int offset, int pageSize, CancellationToken ct);
    Task<IReadOnlyList<MovementRow>> InventoryMovementsListAsync(string actorPublicID, string? warehousePublicID, string? productPublicID, DateTime? fromUtc, DateTime? toUtc, int offset, int pageSize, CancellationToken ct);
}

public sealed class InventoryRepository(SqlExecutor sql) : IInventoryRepository
{
    public Task<OperationResult> InventoryMoveAsync(string actorPublicID, string operationReference, string warehousePublicID, string productPublicID, string movementType, int quantity, string reason, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Inventory_Move", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@WarehousePublicID", warehousePublicID, 32),
            SqlArgs.V("@ProductPublicID", productPublicID, 32),
            SqlArgs.V("@MovementType", movementType, 10),
            SqlArgs.I("@Quantity", quantity),
            SqlArgs.N("@Reason", reason, 500));

    public Task<OperationResult> InventorySoftDeleteAsync(string actorPublicID, string operationReference, string inventoryPublicID, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Inventory_SoftDelete", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@InventoryPublicID", inventoryPublicID, 32));

    public Task<IReadOnlyList<InventoryRow>> InventoryListAsync(string actorPublicID, string? warehousePublicID, string? productPublicID, int offset, int pageSize, CancellationToken ct) =>
        sql.QueryAsync<IReadOnlyList<InventoryRow>>("api.SP_Inventory_List", (r, token) => SqlRead.List(r, ResultMapper.InventoryRow, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@WarehousePublicID", warehousePublicID, 32),
            SqlArgs.V("@ProductPublicID", productPublicID, 32),
            SqlArgs.I("@Offset", offset),
            SqlArgs.I("@PageSize", pageSize));

    public Task<IReadOnlyList<MovementRow>> InventoryMovementsListAsync(string actorPublicID, string? warehousePublicID, string? productPublicID, DateTime? fromUtc, DateTime? toUtc, int offset, int pageSize, CancellationToken ct) =>
        sql.QueryAsync<IReadOnlyList<MovementRow>>("api.SP_InventoryMovements_List", (r, token) => SqlRead.List(r, ResultMapper.MovementRow, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@WarehousePublicID", warehousePublicID, 32),
            SqlArgs.V("@ProductPublicID", productPublicID, 32),
            SqlArgs.T("@FromUtc", fromUtc),
            SqlArgs.T("@ToUtc", toUtc),
            SqlArgs.I("@Offset", offset),
            SqlArgs.I("@PageSize", pageSize));
}
