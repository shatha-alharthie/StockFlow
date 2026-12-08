using StockFlow.DAL.Models;
namespace StockFlow.DAL.Repositories;

public interface ICatalogRepository
{
    Task<OperationResult> CitiesSaveAsync(string actorPublicID, string operationReference, string code, string name, CancellationToken ct);
    Task<OperationResult> ProductsSaveAsync(string actorPublicID, string operationReference, string sku, string name, string? description, string? productPublicID, CancellationToken ct);
    Task<OperationResult> WarehousesSaveAsync(string actorPublicID, string operationReference, string code, string name, string cityCode, string address, decimal? capacityM2, string? warehousePublicID, CancellationToken ct);
    Task<OperationResult> ProductsSetActiveAsync(string actorPublicID, string operationReference, string productPublicID, bool isActive, CancellationToken ct);
    Task<OperationResult> WarehousesSetActiveAsync(string actorPublicID, string operationReference, string warehousePublicID, bool isActive, CancellationToken ct);
    Task<CatalogResult> CatalogListAsync(string actorPublicID, CancellationToken ct);
}

public sealed class CatalogRepository(SqlExecutor sql) : ICatalogRepository
{
    public Task<OperationResult> CitiesSaveAsync(string actorPublicID, string operationReference, string code, string name, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Cities_Save", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@Code", code, 12),
            SqlArgs.N("@Name", name, 150));

    public Task<OperationResult> ProductsSaveAsync(string actorPublicID, string operationReference, string sku, string name, string? description, string? productPublicID, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Products_Save", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@SKU", sku, 50),
            SqlArgs.N("@Name", name, 150),
            SqlArgs.N("@Description", description, 500),
            SqlArgs.V("@ProductPublicID", productPublicID, 32));

    public Task<OperationResult> WarehousesSaveAsync(string actorPublicID, string operationReference, string code, string name, string cityCode, string address, decimal? capacityM2, string? warehousePublicID, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Warehouses_Save", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@Code", code, 30),
            SqlArgs.N("@Name", name, 150),
            SqlArgs.V("@CityCode", cityCode, 12),
            SqlArgs.N("@Address", address, 500),
            SqlArgs.D("@CapacityM2", capacityM2),
            SqlArgs.V("@WarehousePublicID", warehousePublicID, 32));

    public Task<OperationResult> ProductsSetActiveAsync(string actorPublicID, string operationReference, string productPublicID, bool isActive, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Products_SetActive", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@ProductPublicID", productPublicID, 32),
            SqlArgs.B("@IsActive", isActive));

    public Task<OperationResult> WarehousesSetActiveAsync(string actorPublicID, string operationReference, string warehousePublicID, bool isActive, CancellationToken ct) =>
        sql.QueryAsync<OperationResult>("api.SP_Warehouses_SetActive", (r, token) => SqlRead.One(r, ResultMapper.OperationResult, token), ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32),
            SqlArgs.V("@OperationReference", operationReference, 64),
            SqlArgs.V("@WarehousePublicID", warehousePublicID, 32),
            SqlArgs.B("@IsActive", isActive));

    public Task<CatalogResult> CatalogListAsync(string actorPublicID, CancellationToken ct) =>
        sql.QueryAsync<CatalogResult>("api.SP_Catalog_List", async (r, token) => { var cities = await SqlRead.List(r, ResultMapper.CityRow, token); await SqlRead.Next(r, token); var products = await SqlRead.List(r, ResultMapper.ProductRow, token); await SqlRead.Next(r, token); var warehouses = await SqlRead.List(r, ResultMapper.WarehouseRow, token); return new CatalogResult(cities, products, warehouses); }, ct,
            SqlArgs.V("@ActorPublicID", actorPublicID, 32));
}
