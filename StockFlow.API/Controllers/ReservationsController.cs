using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockFlow.BLL.Contracts;
using StockFlow.BLL.Services;
using StockFlow.DAL.Models;
namespace StockFlow.API.Controllers;

[Route("api/reservations")]
public sealed class ReservationsController(ReservationsService service) : SecuredController
{
    [HttpPost]
    [Authorize(Roles = Roles.Write)]
    public Task<OperationResult> Create([FromHeader(Name = "Idempotency-Key")] string key, [FromBody] ReserveRequest request, CancellationToken ct) =>
        service.CreateAsync(Actor, key, request, ct);

    [HttpPost("{reservationPublicId}/resolve")]
    [Authorize(Roles = Roles.Write)]
    public Task<OperationResult> Resolve([FromHeader(Name = "Idempotency-Key")] string key, [FromRoute] string reservationPublicId, [FromBody] ResolveRequest request, CancellationToken ct) =>
        service.ResolveAsync(Actor, key, reservationPublicId, request, ct);

    [HttpGet]
    public Task<IReadOnlyList<ReservationRow>> List(CancellationToken ct, [FromQuery] string? status = null, [FromQuery] int offset = 0, [FromQuery] int pageSize = 50) =>
        service.ListAsync(Actor, status, offset, pageSize, ct);
}
