using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockFlow.BLL.Contracts;
using StockFlow.BLL.Services;
using StockFlow.DAL.Models;
namespace StockFlow.API.Controllers;

[Route("api/catalog")]
public sealed class CatalogController(CatalogService service) : SecuredController
{
    [HttpPut("cities")]
    [Authorize(Roles = Roles.Manager)]
    public Task<OperationResult> SaveCity([FromHeader(Name = "Idempotency-Key")] string key, [FromBody] CityRequest request, CancellationToken ct) =>
        service.SaveCityAsync(Actor, key, request, ct);

    [HttpPost("products")]
    [Authorize(Roles = Roles.Manager)]
    public Task<OperationResult> CreateProduct([FromHeader(Name = "Idempotency-Key")] string key, [FromBody] ProductRequest request, CancellationToken ct) =>
        service.CreateProductAsync(Actor, key, request, ct);

    [HttpPut("products/{productPublicId}")]
    [Authorize(Roles = Roles.Manager)]
    public Task<OperationResult> UpdateProduct([FromHeader(Name = "Idempotency-Key")] string key, [FromRoute] string productPublicId, [FromBody] ProductRequest request, CancellationToken ct) =>
        service.UpdateProductAsync(Actor, key, productPublicId, request, ct);

    [HttpPost("warehouses")]
    [Authorize(Roles = Roles.Manager)]
    public Task<OperationResult> CreateWarehouse([FromHeader(Name = "Idempotency-Key")] string key, [FromBody] WarehouseRequest request, CancellationToken ct) =>
        service.CreateWarehouseAsync(Actor, key, request, ct);

    [HttpPut("warehouses/{warehousePublicId}")]
    [Authorize(Roles = Roles.Manager)]
    public Task<OperationResult> UpdateWarehouse([FromHeader(Name = "Idempotency-Key")] string key, [FromRoute] string warehousePublicId, [FromBody] WarehouseRequest request, CancellationToken ct) =>
        service.UpdateWarehouseAsync(Actor, key, warehousePublicId, request, ct);

    [HttpPatch("products/{productPublicId}/active")]
    [Authorize(Roles = Roles.Manager)]
    public Task<OperationResult> SetProductActive([FromHeader(Name = "Idempotency-Key")] string key, [FromRoute] string productPublicId, [FromBody] ActiveRequest request, CancellationToken ct) =>
        service.SetProductActiveAsync(Actor, key, productPublicId, request, ct);

    [HttpPatch("warehouses/{warehousePublicId}/active")]
    [Authorize(Roles = Roles.Manager)]
    public Task<OperationResult> SetWarehouseActive([FromHeader(Name = "Idempotency-Key")] string key, [FromRoute] string warehousePublicId, [FromBody] ActiveRequest request, CancellationToken ct) =>
        service.SetWarehouseActiveAsync(Actor, key, warehousePublicId, request, ct);

    [HttpGet]
    public Task<CatalogResult> List(CancellationToken ct) =>
        service.ListAsync(Actor, ct);
}
