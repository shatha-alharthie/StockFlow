using StockFlow.DAL.Repositories;
using StockFlow.DAL.Models;
using StockFlow.BLL.Contracts;
namespace StockFlow.BLL.Services;

public sealed class ReservationsService(IReservationsRepository repository)
{
    public Task<OperationResult> CreateAsync(string actor, string key, ReserveRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Validate(request);
        return repository.ReservationsCreateAsync(actor, key, request.InventoryPublicId, request.OrderReference, request.Quantity, request.RequestingWarehousePublicId, ct);
    }

    public Task<OperationResult> ResolveAsync(string actor, string key, string reservationPublicId, ResolveRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Id(reservationPublicId);
        Rules.Validate(request);
        return repository.ReservationsResolveAsync(actor, key, reservationPublicId, request.Resolution, ct);
    }

    public Task<IReadOnlyList<ReservationRow>> ListAsync(string actor, string? status, int offset, int pageSize, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.ReservationStatus(status); Rules.Page(offset, pageSize);
        return repository.ReservationsListAsync(actor, status, offset, pageSize, ct);
    }
}
