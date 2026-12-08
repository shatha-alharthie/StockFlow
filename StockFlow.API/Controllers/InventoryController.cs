using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockFlow.BLL.Contracts;
using StockFlow.BLL.Services;
using StockFlow.DAL.Models;
namespace StockFlow.API.Controllers;

[Route("api/inventory")]
public sealed class InventoryController(InventoryService service) : SecuredController
{
    [HttpPost("movements")]
    [Authorize(Roles = Roles.Write)]
    public Task<OperationResult> Move([FromHeader(Name = "Idempotency-Key")] string key, [FromBody] MoveRequest request, CancellationToken ct) =>
        service.MoveAsync(Actor, key, request, ct);

    [HttpDelete("{inventoryPublicId}")]
    [Authorize(Roles = Roles.Manager)]
    public Task<OperationResult> SoftDelete([FromHeader(Name = "Idempotency-Key")] string key, [FromRoute] string inventoryPublicId, CancellationToken ct) =>
        service.SoftDeleteAsync(Actor, key, inventoryPublicId, ct);

    [HttpGet]
    public Task<IReadOnlyList<InventoryRow>> List(CancellationToken ct, [FromQuery] string? warehousePublicId = null, [FromQuery] string? productPublicId = null, [FromQuery] int offset = 0, [FromQuery] int pageSize = 50) =>
        service.ListAsync(Actor, warehousePublicId, productPublicId, offset, pageSize, ct);

    [HttpGet("movements")]
    public Task<IReadOnlyList<MovementRow>> Movements(CancellationToken ct, [FromQuery] string? warehousePublicId = null, [FromQuery] string? productPublicId = null, [FromQuery] DateTimeOffset? fromUtc = null, [FromQuery] DateTimeOffset? toUtc = null, [FromQuery] int offset = 0, [FromQuery] int pageSize = 50) =>
        service.MovementsAsync(Actor, warehousePublicId, productPublicId, fromUtc, toUtc, offset, pageSize, ct);
}
