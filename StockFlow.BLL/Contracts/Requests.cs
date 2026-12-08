using System.ComponentModel.DataAnnotations;
namespace StockFlow.BLL.Contracts;

public sealed class MoveRequest
{
    [Required, RegularExpression(Rules.PublicIdPattern)]
    public string WarehousePublicId { get; init; } = null!;
    [Required, RegularExpression(Rules.PublicIdPattern)]
    public string ProductPublicId { get; init; } = null!;
    [Required, RegularExpression("^(Inbound|Outbound)$")]
    public string MovementType { get; init; } = null!;
    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }
    [Required, StringLength(500)]
    public string Reason { get; init; } = null!;
}

public sealed class ReserveRequest
{
    [Required, RegularExpression(Rules.PublicIdPattern)]
    public string InventoryPublicId { get; init; } = null!;
    [Required, StringLength(64), RegularExpression(Rules.ReferencePattern)]
    public string OrderReference { get; init; } = null!;
    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }
    [RegularExpression(Rules.PublicIdPattern)]
    public string? RequestingWarehousePublicId { get; init; }
}

public sealed class ResolveRequest
{
    [Required, RegularExpression("^(Fulfilled|Cancelled)$")]
    public string Resolution { get; init; } = null!;
}

public sealed class TransferItemRequest
{
    [Required, RegularExpression(Rules.PublicIdPattern)]
    public string ProductPublicId { get; init; } = null!;
    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }
}

public sealed class TransferCreateRequest
{
    [Required, RegularExpression(Rules.PublicIdPattern)]
    public string SourceWarehousePublicId { get; init; } = null!;
    [Required, RegularExpression(Rules.PublicIdPattern)]
    public string DestinationWarehousePublicId { get; init; } = null!;
    [Required, MinLength(1), MaxLength(200)]
    public List<TransferItemRequest> Items { get; init; } = null!;
}

public sealed class ReceiveRequest
{
    [Required, RegularExpression(Rules.PublicIdPattern)]
    public string ProductPublicId { get; init; } = null!;
    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }
}

public sealed class CityRequest
{
    [Required, StringLength(12), RegularExpression(Rules.ReferencePattern)]
    public string Code { get; init; } = null!;
    [Required, StringLength(150)]
    public string Name { get; init; } = null!;
}

public sealed class ProductRequest
{
    [Required, StringLength(50), RegularExpression(Rules.ReferencePattern)]
    public string Sku { get; init; } = null!;
    [Required, StringLength(150)]
    public string Name { get; init; } = null!;
    [StringLength(500)]
    public string? Description { get; init; }
}

public sealed class WarehouseRequest
{
    [Required, StringLength(30), RegularExpression(Rules.ReferencePattern)]
    public string Code { get; init; } = null!;
    [Required, StringLength(150)]
    public string Name { get; init; } = null!;
    [Required, StringLength(12), RegularExpression(Rules.ReferencePattern)]
    public string CityCode { get; init; } = null!;
    [Required, StringLength(500)]
    public string Address { get; init; } = null!;
    [Range(typeof(decimal), "0.01", "9999999999.99")]
    public decimal? CapacityM2 { get; init; }
}

public sealed class ActiveRequest
{
    [Required]
    public bool? IsActive { get; init; }
}

public sealed class UserCreateRequest
{
    [Required, StringLength(150)]
    public string Name { get; init; } = null!;
    [Required, StringLength(100)]
    public string Username { get; init; } = null!;
    [Required, StringLength(128, MinimumLength = 12)]
    public string Password { get; init; } = null!;
    [Required, RegularExpression("^(InventoryManager|Operator|Viewer)$")]
    public string RoleName { get; init; } = null!;
}

public sealed class AssignmentRequest
{
    [Required]
    public bool? Assigned { get; init; }
}

public sealed class LoginRequest
{
    [Required, StringLength(100)]
    public string Username { get; init; } = null!;
    [Required, StringLength(128)]
    public string Password { get; init; } = null!;
}

public sealed class RefreshRequest
{
    [Required, RegularExpression(Rules.RefreshPattern)]
    public string RefreshToken { get; init; } = null!;
}

public sealed record TokenResponse(string AccessToken, DateTime AccessExpiresAtUtc, string RefreshToken, DateTime RefreshExpiresAtUtc, string UserPublicId, string Role);
public sealed record AccessGrant(string Token, DateTime ExpiresAtUtc);
