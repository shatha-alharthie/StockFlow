using Microsoft.Data.SqlClient;
namespace StockFlow.DAL.Models;

internal static class ResultMapper
{
    public static OperationResult OperationResult(SqlDataReader r) => new(
        SqlRead.S(r, "PublicID"),
        SqlRead.B(r, "Replayed"));

    public static Credentials Credentials(SqlDataReader r) => new(
        SqlRead.S(r, "PublicID"),
        SqlRead.S(r, "Username"),
        SqlRead.S(r, "PasswordHash"),
        SqlRead.S(r, "Role"));

    public static SessionIdentity SessionIdentity(SqlDataReader r) => new(
        SqlRead.S(r, "UserPublicID"),
        SqlRead.S(r, "Role"));

    public static InventoryRow InventoryRow(SqlDataReader r) => new(
        SqlRead.S(r, "InventoryPublicID"),
        SqlRead.S(r, "ProductPublicID"),
        SqlRead.S(r, "SKU"),
        SqlRead.S(r, "ProductName"),
        SqlRead.S(r, "WarehousePublicID"),
        SqlRead.S(r, "WarehouseName"),
        SqlRead.I(r, "OnHandQuantity"),
        SqlRead.I(r, "ReservedQuantity"),
        SqlRead.I(r, "AvailableQuantity"),
        SqlRead.B(r, "ProductIsActive"),
        SqlRead.B(r, "WarehouseIsActive"));

    public static MovementRow MovementRow(SqlDataReader r) => new(
        SqlRead.S(r, "PublicID"),
        SqlRead.S(r, "ProductPublicID"),
        SqlRead.S(r, "WarehousePublicID"),
        SqlRead.S(r, "MovementType"),
        SqlRead.I(r, "Quantity"),
        SqlRead.S(r, "OperationReference"),
        SqlRead.S(r, "Reason"),
        SqlRead.T(r, "CreatedAt"),
        SqlRead.S(r, "ActorPublicID"),
        SqlRead.NS(r, "ReservationPublicID"),
        SqlRead.NS(r, "TransferPublicID"));

    public static ReservationRow ReservationRow(SqlDataReader r) => new(
        SqlRead.S(r, "PublicID"),
        SqlRead.S(r, "InventoryPublicID"),
        SqlRead.S(r, "ProductPublicID"),
        SqlRead.S(r, "WarehousePublicID"),
        SqlRead.NS(r, "RequestingWarehousePublicID"),
        SqlRead.S(r, "OrderReference"),
        SqlRead.I(r, "Quantity"),
        SqlRead.S(r, "Status"),
        SqlRead.T(r, "CreatedAt"),
        SqlRead.NT(r, "ResolvedAt"),
        SqlRead.S(r, "ReservedByPublicID"),
        SqlRead.NS(r, "ResolvedByPublicID"));

    public static TransferHeader TransferHeader(SqlDataReader r) => new(
        SqlRead.S(r, "PublicID"),
        SqlRead.S(r, "SourceWarehousePublicID"),
        SqlRead.S(r, "DestinationWarehousePublicID"),
        SqlRead.S(r, "Status"),
        SqlRead.T(r, "CreatedAt"),
        SqlRead.NT(r, "SentAt"),
        SqlRead.NT(r, "ReceivedAt"),
        SqlRead.S(r, "CreatedByPublicID"),
        SqlRead.NS(r, "SentByPublicID"),
        SqlRead.NS(r, "ReceivedByPublicID"));

    public static TransferItemRow TransferItemRow(SqlDataReader r) => new(
        SqlRead.S(r, "ProductPublicID"),
        SqlRead.S(r, "SKU"),
        SqlRead.S(r, "Name"),
        SqlRead.I(r, "SentQuantity"),
        SqlRead.I(r, "ReceivedQuantity"),
        SqlRead.I(r, "OutstandingQuantity"));

    public static CityRow CityRow(SqlDataReader r) => new(
        SqlRead.S(r, "Code"),
        SqlRead.S(r, "Name"));

    public static ProductRow ProductRow(SqlDataReader r) => new(
        SqlRead.S(r, "PublicID"),
        SqlRead.S(r, "SKU"),
        SqlRead.S(r, "Name"),
        SqlRead.NS(r, "Description"),
        SqlRead.B(r, "IsActive"));

    public static WarehouseRow WarehouseRow(SqlDataReader r) => new(
        SqlRead.S(r, "PublicID"),
        SqlRead.S(r, "Code"),
        SqlRead.S(r, "Name"),
        SqlRead.S(r, "CityCode"),
        SqlRead.S(r, "Address"),
        SqlRead.ND(r, "CapacityM2"),
        SqlRead.B(r, "IsActive"));

}
