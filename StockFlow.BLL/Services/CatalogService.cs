using StockFlow.DAL.Repositories;
using StockFlow.DAL.Models;
using StockFlow.BLL.Contracts;
namespace StockFlow.BLL.Services;

public sealed class CatalogService(ICatalogRepository repository)
{
    public Task<OperationResult> SaveCityAsync(string actor, string key, CityRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Validate(request);
        return repository.CitiesSaveAsync(actor, key, request.Code, request.Name, ct);
    }

    public Task<OperationResult> CreateProductAsync(string actor, string key, ProductRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Validate(request);
        return repository.ProductsSaveAsync(actor, key, request.Sku, request.Name, request.Description, null, ct);
    }

    public Task<OperationResult> UpdateProductAsync(string actor, string key, string productPublicId, ProductRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Id(productPublicId);
        Rules.Validate(request);
        return repository.ProductsSaveAsync(actor, key, request.Sku, request.Name, request.Description, productPublicId, ct);
    }

    public Task<OperationResult> CreateWarehouseAsync(string actor, string key, WarehouseRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Validate(request);
        ValidateCapacity(request.CapacityM2);
        return repository.WarehousesSaveAsync(actor, key, request.Code, request.Name, request.CityCode, request.Address, request.CapacityM2, null, ct);
    }

    public Task<OperationResult> UpdateWarehouseAsync(string actor, string key, string warehousePublicId, WarehouseRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Id(warehousePublicId);
        Rules.Validate(request);
        ValidateCapacity(request.CapacityM2);
        return repository.WarehousesSaveAsync(actor, key, request.Code, request.Name, request.CityCode, request.Address, request.CapacityM2, warehousePublicId, ct);
    }

    public Task<OperationResult> SetProductActiveAsync(string actor, string key, string productPublicId, ActiveRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Id(productPublicId);
        Rules.Validate(request);
        return repository.ProductsSetActiveAsync(actor, key, productPublicId, request.IsActive!.Value, ct);
    }

    public Task<OperationResult> SetWarehouseActiveAsync(string actor, string key, string warehousePublicId, ActiveRequest request, CancellationToken ct)
    {
        Rules.Id(actor);
        Rules.Operation(key);
        Rules.Id(warehousePublicId);
        Rules.Validate(request);
        return repository.WarehousesSetActiveAsync(actor, key, warehousePublicId, request.IsActive!.Value, ct);
    }

    public Task<CatalogResult> ListAsync(string actor, CancellationToken ct)
    {
        Rules.Id(actor);
        return repository.CatalogListAsync(actor, ct);
    }
    private static void ValidateCapacity(decimal? value)
    {
        if (value.HasValue && decimal.Round(value.Value, 2) != value.Value) throw new System.ComponentModel.DataAnnotations.ValidationException("Capacity supports two decimal places.");
    }
}
