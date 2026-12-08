using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
namespace StockFlow.BLL;

public static class Rules
{
    public const string PublicIdPattern = @"\A(?:[0-9]{6}|[0-9]{9})\z";
    public const string ReferencePattern = @"\A[A-Za-z0-9._:/-]+\z";
    public const string RefreshPattern = @"\A[A-Za-z0-9_-]{43}\z";
    public static void Validate(object request) => Validator.ValidateObject(request, new ValidationContext(request), true);
    public static void Id(string value) { if (value is null || !Regex.IsMatch(value, PublicIdPattern)) throw new ValidationException("Invalid public ID."); }
    public static void OptionalId(string? value) { if (value is not null) Id(value); }
    public static void Operation(string key) { if (key is null || key.Length > 64 || !Regex.IsMatch(key, ReferencePattern)) throw new ValidationException("Idempotency-Key must contain 1–64 ASCII reference characters."); }
    public static void Page(int offset, int size) { if (offset < 0 || size is < 1 or > 200) throw new ValidationException("Invalid pagination."); }
    public static void ReservationStatus(string? status) { if (status is not (null or "Reserved" or "Fulfilled" or "Cancelled")) throw new ValidationException("Invalid reservation status."); }
    public static void DateRange(DateTimeOffset? from, DateTimeOffset? to) { if (from.HasValue && to.HasValue && from >= to) throw new ValidationException("From must precede To."); }
    public static void Transfer(Contracts.TransferCreateRequest request)
    {
        Validate(request);
        if (request.SourceWarehousePublicId == request.DestinationWarehousePublicId) throw new ValidationException("Warehouses must differ.");
        var products = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in request.Items)
        {
            if (item is null) throw new ValidationException("Transfer item is required.");
            Validate(item);
            if (!products.Add(item.ProductPublicId)) throw new ValidationException("Duplicate transfer product.");
        }
    }
}
