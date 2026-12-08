using System.ComponentModel.DataAnnotations;
using StockFlow.BLL;
using StockFlow.BLL.Contracts;
using StockFlow.BLL.Security;
using Xunit;

namespace StockFlow.UnitTests;

public class RulesTests
{
    private static readonly string A = "100001";
    private static readonly string B = "100002";

    [Theory]
    [InlineData(0, 1)]
    [InlineData(20, 200)]
    public void ValidPagination(int offset, int size) => Rules.Page(offset, size);

    [Theory]
    [InlineData(-1, 50)]
    [InlineData(0, 0)]
    [InlineData(0, 201)]
    public void RejectInvalidPagination(int offset, int size) => Assert.Throws<ValidationException>(() => Rules.Page(offset, size));

    [Theory]
    [InlineData("")]
    [InlineData("invalid id")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\n")]
    public void RejectInvalidPublicId(string id) => Assert.Throws<ValidationException>(() => Rules.Id(id));

    [Fact]
    public void RejectInvalidOperationKey()
    {
        Assert.Throws<ValidationException>(() => Rules.Operation(new string('a', 65)));
        Assert.Throws<ValidationException>(() => Rules.Operation("key\n"));
        Rules.Operation("order-001:receive");
    }

    [Fact]
    public void RejectDuplicateTransferItems()
    {
        var request = new TransferCreateRequest { SourceWarehousePublicId = A, DestinationWarehousePublicId = B,
            Items = [new() { ProductPublicId = A, Quantity = 5 }, new() { ProductPublicId = A, Quantity = 10 }] };
        Assert.Throws<ValidationException>(() => Rules.Transfer(request));
    }

    [Fact]
    public void RejectSameWarehouse()
    {
        var request = new TransferCreateRequest { SourceWarehousePublicId = A, DestinationWarehousePublicId = A,
            Items = [new() { ProductPublicId = B, Quantity = 5 }] };
        Assert.Throws<ValidationException>(() => Rules.Transfer(request));
    }

    [Fact]
    public void RejectZeroReservation()
    {
        var request = new ReserveRequest { InventoryPublicId = A, OrderReference = "order-1", Quantity = 0 };
        Assert.Throws<ValidationException>(() => Rules.Validate(request));
    }

    [Fact]
    public void ValidTransfer()
    {
        Rules.Transfer(new TransferCreateRequest { SourceWarehousePublicId = A, DestinationWarehousePublicId = B,
            Items = [new() { ProductPublicId = A, Quantity = 2 }] });
    }

    [Fact]
    public void PasswordHashSupportsRetryWithoutChangingSaltAcrossSameOperation()
    {
        var codec = new PasswordCodec(Enumerable.Range(1,32).Select(x => (byte)x).ToArray());
        const string password = "a-long-test-password";
        var hash = codec.HashForOperation(password, A, "request-1");
        Assert.Equal(hash, codec.HashForOperation(password, A, "request-1"));
        Assert.NotEqual(hash, codec.HashForOperation(password, A, "request-2"));
        Assert.NotEqual(hash, codec.HashForOperation(password, B, "request-1"));
        Assert.StartsWith("$2b$12$", hash);
        Assert.Equal(60, hash.Length);
        Assert.NotEqual(hash, codec.HashForOperation("another-valid-password", A, "request-1"));
        Assert.True(PasswordCodec.Verify(password, hash));
        Assert.False(PasswordCodec.Verify("wrong", hash));
        Assert.False(PasswordCodec.Verify(password, "not-a-hash"));
    }

    [Fact]
    public void RefreshTokensAreRandomAndHashesMatchDatabaseFormat()
    {
        var token = RefreshTokens.Generate();
        Assert.Matches(Rules.RefreshPattern, token);
        Assert.NotEqual(token, RefreshTokens.Generate());
        Assert.Matches("^[0-9a-f]{64}$", RefreshTokens.Hash(token));
    }
}
