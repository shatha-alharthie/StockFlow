using StockFlow.DAL.Repositories;
using StockFlow.DAL.Models;
using StockFlow.BLL.Contracts;
using System.Text.Json;
namespace StockFlow.BLL.Services;

public sealed class TransfersService(ITransfersRepository repository)
{
    public Task<OperationResult> CreateAsync(string actor, string key, TransferCreateRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Transfer(request);
        var itemsJson = JsonSerializer.Serialize(request.Items.OrderBy(x => x.ProductPublicId, StringComparer.Ordinal), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        return repository.TransfersCreateAsync(actor, key, request.SourceWarehousePublicId, request.DestinationWarehousePublicId, itemsJson, ct);
    }

    public Task<OperationResult> SendAsync(string actor, string key, string transferPublicId, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Id(transferPublicId);
        return repository.TransfersSendAsync(actor, key, transferPublicId, ct);
    }

    public Task<OperationResult> ReceiveAsync(string actor, string key, string transferPublicId, ReceiveRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Id(transferPublicId);
        Rules.Validate(request);
        return repository.TransfersReceiveAsync(actor, key, transferPublicId, request.ProductPublicId, request.Quantity, ct);
    }

    public Task<OperationResult> CancelAsync(string actor, string key, string transferPublicId, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Id(transferPublicId);
        return repository.TransfersCancelAsync(actor, key, transferPublicId, ct);
    }

    public Task<TransferDetails> GetAsync(string actor, string transferPublicId, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Id(transferPublicId);
        return repository.TransfersGetAsync(actor, transferPublicId, ct);
    }
}
