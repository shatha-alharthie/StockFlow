using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockFlow.BLL.Contracts;
using StockFlow.BLL.Services;
using StockFlow.DAL.Models;
namespace StockFlow.API.Controllers;

[Route("api/transfers")]
public sealed class TransfersController(TransfersService service) : SecuredController
{
    [HttpPost]
    [Authorize(Roles = Roles.Write)]
    public Task<OperationResult> Create([FromHeader(Name = "Idempotency-Key")] string key, [FromBody] TransferCreateRequest request, CancellationToken ct) =>
        service.CreateAsync(Actor, key, request, ct);

    [HttpPost("{transferPublicId}/send")]
    [Authorize(Roles = Roles.Write)]
    public Task<OperationResult> Send([FromHeader(Name = "Idempotency-Key")] string key, [FromRoute] string transferPublicId, CancellationToken ct) =>
        service.SendAsync(Actor, key, transferPublicId, ct);

    [HttpPost("{transferPublicId}/receive")]
    [Authorize(Roles = Roles.Write)]
    public Task<OperationResult> Receive([FromHeader(Name = "Idempotency-Key")] string key, [FromRoute] string transferPublicId, [FromBody] ReceiveRequest request, CancellationToken ct) =>
        service.ReceiveAsync(Actor, key, transferPublicId, request, ct);

    [HttpPost("{transferPublicId}/cancel")]
    [Authorize(Roles = Roles.Write)]
    public Task<OperationResult> Cancel([FromHeader(Name = "Idempotency-Key")] string key, [FromRoute] string transferPublicId, CancellationToken ct) =>
        service.CancelAsync(Actor, key, transferPublicId, ct);

    [HttpGet("{transferPublicId}")]
    public Task<TransferDetails> Get([FromRoute] string transferPublicId, CancellationToken ct) =>
        service.GetAsync(Actor, transferPublicId, ct);
}
