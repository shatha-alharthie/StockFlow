using StockFlow.DAL.Models;
namespace StockFlow.DAL.Repositories;

public interface ITransfersRepository
{
    Task<OperationResult> TransfersCreateAsync(string actorPublicID, string operationReference, string sourceWarehousePublicID, string destinationWarehousePublicID, string itemsJson, CancellationToken ct);
    Task<OperationResult> TransfersSendAsync(string actorPublicID, string operationReference, string transferPublicID, CancellationToken ct);
    Task<OperationResult> TransfersReceiveAsync(string actorPublicID, string operationReference, string transferPublicID, string productPublicID, int quantity, CancellationToken ct);
    Task<OperationResult> TransfersCancelAsync(string actorPublicID, string operationReference, string transferPublicID, CancellationToken ct);
    Task<TransferDetails> TransfersGetAsync(string actorPublicID, string transferPublicID, CancellationToken ct);
}

public sealed class TransfersRepository(SqlExecutor sql) : ITransfersRepository
{
    public Task<OperationResult> TransfersCreateAsync(string actorPublicID, string operationReference, string sourceWarehousePublicID, string destinationWarehousePublicID, string itemsJson, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Transfers_Create", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@SourceWarehousePublicID", sourceWarehousePublicID, 32),
            SqlArgs.V("@DestinationWarehousePublicID", destinationWarehousePublicID, 32),
            SqlArgs.N("@ItemsJson", itemsJson, -1));

    public Task<OperationResult> TransfersSendAsync(string actorPublicID, string operationReference, string transferPublicID, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Transfers_Send", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@TransferPublicID", transferPublicID, 32));

    public Task<OperationResult> TransfersReceiveAsync(string actorPublicID, string operationReference, string transferPublicID, string productPublicID, int quantity, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Transfers_Receive", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@TransferPublicID", transferPublicID, 32),
            SqlArgs.V("@ProductPublicID", productPublicID, 32),
            SqlArgs.I("@Quantity", quantity));

    public Task<OperationResult> TransfersCancelAsync(string actorPublicID, string operationReference, string transferPublicID, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Transfers_Cancel", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@TransferPublicID", transferPublicID, 32));

    public Task<TransferDetails> TransfersGetAsync(string actorPublicID, string transferPublicID, CancellationToken ct) =>
        sql.QueryAsync<TransferDetails>("api.SP_Transfers_Get", async (r, token) => { var header = await SqlRead.One(r, ResultMapper.TransferHeader, token); await SqlRead.Next(r, token); var items = await SqlRead.List(r, ResultMapper.TransferItemRow, token); return new TransferDetails(header, items); }, ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@TransferPublicID", transferPublicID, 32));
}
