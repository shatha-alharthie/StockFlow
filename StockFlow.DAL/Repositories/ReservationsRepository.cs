using StockFlow.DAL.Models;
namespace StockFlow.DAL.Repositories;

public interface IReservationsRepository
{
    Task<OperationResult> ReservationsCreateAsync(string actorPublicID, string operationReference, string inventoryPublicID, string orderReference, int quantity, string? requestingWarehousePublicID, CancellationToken ct);
    Task<OperationResult> ReservationsResolveAsync(string actorPublicID, string operationReference, string reservationPublicID, string resolution, CancellationToken ct);
    Task<IReadOnlyList<ReservationRow>> ReservationsListAsync(string actorPublicID, string? status, int offset, int pageSize, CancellationToken ct);
}

public sealed class ReservationsRepository(SqlExecutor sql) : IReservationsRepository
{
    public Task<OperationResult> ReservationsCreateAsync(string actorPublicID, string operationReference, string inventoryPublicID, string orderReference, int quantity, string? requestingWarehousePublicID, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Reservations_Create", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@InventoryPublicID", inventoryPublicID, 32),
            SqlArgs.V("@OrderReference", orderReference, 64),
            SqlArgs.I("@Quantity", quantity),
            SqlArgs.V("@RequestingWarehousePublicID", requestingWarehousePublicID, 32));

    public Task<OperationResult> ReservationsResolveAsync(string actorPublicID, string operationReference, string reservationPublicID, string resolution, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Reservations_Resolve", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@ReservationPublicID", reservationPublicID, 32),
            SqlArgs.V("@Resolution", resolution, 12));

    public Task<IReadOnlyList<ReservationRow>> ReservationsListAsync(string actorPublicID, string? status, int offset, int pageSize, CancellationToken ct) =>
        sql.QueryAsync<IReadOnlyList<ReservationRow>>("api.SP_Reservations_List", (r, token) => SqlRead.List(r, ResultMapper.ReservationRow, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@Status", status, 12),
            SqlArgs.I("@Offset", offset),
            SqlArgs.I("@PageSize", pageSize));
}
