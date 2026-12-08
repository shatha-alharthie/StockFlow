using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockFlow.BLL.Contracts;
using StockFlow.BLL.Services;
using StockFlow.DAL.Models;
namespace StockFlow.API.Controllers;

[Route("api/users")]
public sealed class UsersController(UsersService service) : SecuredController
{
    [HttpPost]
    [Authorize(Roles = Roles.Manager)]
    public Task<OperationResult> Create([FromHeader(Name = "Idempotency-Key")] string key, [FromBody] UserCreateRequest request, CancellationToken ct) =>
        service.CreateAsync(Actor, key, request, ct);

    [HttpPatch("{userPublicId}/active")]
    [Authorize(Roles = Roles.Manager)]
    public Task<OperationResult> SetActive([FromHeader(Name = "Idempotency-Key")] string key, [FromRoute] string userPublicId, [FromBody] ActiveRequest request, CancellationToken ct) =>
        service.SetActiveAsync(Actor, key, userPublicId, request, ct);

    [HttpPut("{userPublicId}/warehouses/{warehousePublicId}")]
    [Authorize(Roles = Roles.Manager)]
    public Task<OperationResult> SetWarehouse([FromHeader(Name = "Idempotency-Key")] string key, [FromRoute] string userPublicId, [FromRoute] string warehousePublicId, [FromBody] AssignmentRequest request, CancellationToken ct) =>
        service.SetWarehouseAsync(Actor, key, userPublicId, warehousePublicId, request, ct);
}
