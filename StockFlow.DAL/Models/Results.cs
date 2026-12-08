namespace StockFlow.DAL.Models;

public sealed record OperationResult(string PublicID, bool Replayed);
public sealed record Credentials(string PublicID, string Username, string PasswordHash, string Role);
public sealed record SessionIdentity(string UserPublicID, string Role);
public sealed record InventoryRow(string InventoryPublicID, string ProductPublicID, string SKU, string ProductName, string WarehousePublicID, string WarehouseName, int OnHandQuantity, int ReservedQuantity, int AvailableQuantity, bool ProductIsActive, bool WarehouseIsActive);
public sealed record MovementRow(string PublicID, string ProductPublicID, string WarehousePublicID, string MovementType, int Quantity, string OperationReference, string Reason, DateTime CreatedAt, string ActorPublicID, string? ReservationPublicID, string? TransferPublicID);
public sealed record ReservationRow(string PublicID, string InventoryPublicID, string ProductPublicID, string WarehousePublicID, string? RequestingWarehousePublicID, string OrderReference, int Quantity, string Status, DateTime CreatedAt, DateTime? ResolvedAt, string ReservedByPublicID, string? ResolvedByPublicID);
public sealed record TransferHeader(string PublicID, string SourceWarehousePublicID, string DestinationWarehousePublicID, string Status, DateTime CreatedAt, DateTime? SentAt, DateTime? ReceivedAt, string CreatedByPublicID, string? SentByPublicID, string? ReceivedByPublicID);
public sealed record TransferItemRow(string ProductPublicID, string SKU, string Name, int SentQuantity, int ReceivedQuantity, int OutstandingQuantity);
public sealed record CityRow(string Code, string Name);
public sealed record ProductRow(string PublicID, string SKU, string Name, string? Description, bool IsActive);
public sealed record WarehouseRow(string PublicID, string Code, string Name, string CityCode, string Address, decimal? CapacityM2, bool IsActive);
public sealed record CatalogResult(IReadOnlyList<CityRow> Cities, IReadOnlyList<ProductRow> Products, IReadOnlyList<WarehouseRow> Warehouses);
public sealed record TransferDetails(TransferHeader Transfer, IReadOnlyList<TransferItemRow> Items);
