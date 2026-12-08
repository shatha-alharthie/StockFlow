using System.Text.Json;
using Microsoft.Data.SqlClient;
using StockFlow.DAL.Models;
using StockFlow.DAL.Repositories;
using Xunit;

namespace StockFlow.IntegrationTests;

public sealed class InventoryTests(SqlFixture fixture) : IClassFixture<SqlFixture>
{
    private static string Key() => Guid.NewGuid().ToString("N");
    private string Actor => fixture.Manager;
    private CatalogRepository Catalog => new(fixture.Sql);
    private InventoryRepository Inventory => new(fixture.Sql);
    private ReservationsRepository Reservations => new(fixture.Sql);
    private TransfersRepository Transfers => new(fixture.Sql);
    private UsersRepository Users => new(fixture.Sql);
    private AuthRepository Auth => new(fixture.Sql);

    private async Task<(string A, string B, string Product)> SeedAsync(int units = 100)
    {
        var code = Guid.NewGuid().ToString("N")[..10];
        await Catalog.CitiesSaveAsync(Actor, Key(), code, "Test city", default);
        var a = await Catalog.WarehousesSaveAsync(Actor, Key(), "A-" + code, "Test A", code, "Test", null, null, default);
        var b = await Catalog.WarehousesSaveAsync(Actor, Key(), "B-" + code, "Test B", code, "Test", null, null, default);
        var product = await Catalog.ProductsSaveAsync(Actor, Key(), "SKU-" + code, "Test product", null, null, default);
        await Move(a.PublicID, product.PublicID, "Inbound", units, Key());
        return (a.PublicID, b.PublicID, product.PublicID);
    }

    private Task<OperationResult> Move(string warehouse, string product, string type, int quantity, string key) =>
        Inventory.InventoryMoveAsync(Actor, key, warehouse, product, type, quantity, "Integration test", default);

    private async Task<InventoryRow> Balance(string warehouse, string product) =>
        Assert.Single(await Inventory.InventoryListAsync(Actor, warehouse, product, 0, 50, default));

    private static async Task<int> Outcome(Func<Task<OperationResult>> operation)
    {
        try { await operation(); return 0; }
        catch (SqlException e) { return e.Number; }
    }

    private static async Task<T[]> Together<T>(Func<Task<T>> a, Func<Task<T>> b)
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<T> Run(Func<Task<T>> operation) { await gate.Task; return await operation(); }
        var first = Run(a); var second = Run(b);
        gate.SetResult(true);
        return await Task.WhenAll(first, second);
    }

    [Fact]
    public async Task Concurrent_reservations_cannot_oversell()
    {
        var (a, _, p) = await SeedAsync();
        var row = await Balance(a, p);
        Task<int> Reserve() => Outcome(() => Reservations.ReservationsCreateAsync(Actor, Key(), row.InventoryPublicID, Key(), 70, null, default));
        var results = await Together(Reserve, Reserve);
        Assert.Equal(new[] { 0, 50007 }, results.OrderBy(x => x).ToArray());
        row = await Balance(a, p);
        Assert.Equal((100, 70, 30), (row.OnHandQuantity, row.ReservedQuantity, row.AvailableQuantity));
    }

    [Fact]
    public async Task Concurrent_outbound_cannot_oversell()
    {
        var (a, _, p) = await SeedAsync();
        Task<int> Withdraw() => Outcome(() => Move(a, p, "Outbound", 70, Key()));
        var results = await Together(Withdraw, Withdraw);
        Assert.Equal(new[] { 0, 50007 }, results.OrderBy(x => x).ToArray());
        Assert.Equal(30, (await Balance(a, p)).OnHandQuantity);
    }

    [Fact]
    public async Task Concurrent_idempotency_posts_once_and_conflicts_on_changed_quantity()
    {
        var (a, _, p) = await SeedAsync(); var key = Key();
        Task<OperationResult> Inbound() => Move(a, p, "Inbound", 20, key);
        var results = await Together(Inbound, Inbound);
        Assert.Equal(results[0].PublicID, results[1].PublicID);
        Assert.Single(results.Where(x => x.Replayed));
        Assert.Equal(120, (await Balance(a, p)).OnHandQuantity);
        Assert.Equal(50004, (await Assert.ThrowsAsync<SqlException>(() => Move(a, p, "Inbound", 21, key))).Number);
    }

    [Fact]
    public async Task Fulfill_and_cancel_race_has_one_winner()
    {
        var (a, _, p) = await SeedAsync(); var row = await Balance(a, p);
        var reservation = await Reservations.ReservationsCreateAsync(Actor, Key(), row.InventoryPublicID, Key(), 30, null, default);
        var results = await Together(
            () => Outcome(() => Reservations.ReservationsResolveAsync(Actor, Key(), reservation.PublicID, "Fulfilled", default)),
            () => Outcome(() => Reservations.ReservationsResolveAsync(Actor, Key(), reservation.PublicID, "Cancelled", default)));
        Assert.Equal(new[] { 0, 50008 }, results.OrderBy(x => x).ToArray());
        row = await Balance(a, p);
        Assert.Equal(0, row.ReservedQuantity);
        Assert.Equal(results[0] == 0 ? 70 : 100, row.OnHandQuantity);
        Assert.Equal(row.OnHandQuantity, row.AvailableQuantity);
    }

    [Fact]
    public async Task Partial_receipt_preserves_in_transit_quantity_and_replays()
    {
        var (a, b, p) = await SeedAsync();
        var items = JsonSerializer.Serialize(new[] { new { productPublicId = p, quantity = 40 } });
        var transfer = await Transfers.TransfersCreateAsync(Actor, Key(), a, b, items, default);
        await Transfers.TransfersSendAsync(Actor, Key(), transfer.PublicID, default);
        var receiptKey = Key();
        var first = await Transfers.TransfersReceiveAsync(Actor, receiptKey, transfer.PublicID, p, 15, default);
        var replay = await Transfers.TransfersReceiveAsync(Actor, receiptKey, transfer.PublicID, p, 15, default);
        Assert.Equal(first.PublicID, replay.PublicID); Assert.True(replay.Replayed);
        var detail = await Transfers.TransfersGetAsync(Actor, transfer.PublicID, default);
        Assert.Equal("PartiallyReceived", detail.Transfer.Status);
        Assert.Equal(25, Assert.Single(detail.Items).OutstandingQuantity);
        Assert.Equal(100, (await Balance(a, p)).OnHandQuantity + (await Balance(b, p)).OnHandQuantity + detail.Items.Sum(x => x.OutstandingQuantity));
        Assert.Equal(50007, (await Assert.ThrowsAsync<SqlException>(() => Transfers.TransfersReceiveAsync(Actor, Key(), transfer.PublicID, p, 26, default))).Number);
        await Transfers.TransfersReceiveAsync(Actor, Key(), transfer.PublicID, p, 25, default);
        Assert.Equal("Received", (await Transfers.TransfersGetAsync(Actor, transfer.PublicID, default)).Transfer.Status);
        Assert.Equal(40, (await Balance(b, p)).OnHandQuantity);
    }

    [Fact]
    public async Task Dispatch_rolls_back_earlier_item_when_later_item_has_insufficient_stock()
    {
        var (a, b, p) = await SeedAsync();
        var other = await Catalog.ProductsSaveAsync(Actor, Key(), "SKU-" + Key(), "Second product", null, null, default);
        await Move(a, other.PublicID, "Inbound", 10, Key());
        var items = JsonSerializer.Serialize(new[] { new { productPublicId = p, quantity = 40 }, new { productPublicId = other.PublicID, quantity = 20 } });
        var transfer = await Transfers.TransfersCreateAsync(Actor, Key(), a, b, items, default);
        Assert.Equal(50007, (await Assert.ThrowsAsync<SqlException>(() => Transfers.TransfersSendAsync(Actor, Key(), transfer.PublicID, default))).Number);
        Assert.Equal(100, (await Balance(a, p)).OnHandQuantity);
        Assert.Equal(10, (await Balance(a, other.PublicID)).OnHandQuantity);
        Assert.Equal("Draft", (await Transfers.TransfersGetAsync(Actor, transfer.PublicID, default)).Transfer.Status);
    }

    [Fact]
    public async Task Operator_is_scoped_and_viewer_cannot_write()
    {
        var (a, b, p) = await SeedAsync();
        var op = await Users.UsersCreateAsync(Actor, Key(), "Test operator", Key(), "TEST_ONLY_NOT_A_LOGIN_HASH", "Operator", default);
        var viewer = await Users.UsersCreateAsync(Actor, Key(), "Test viewer", Key(), "TEST_ONLY_NOT_A_LOGIN_HASH", "Viewer", default);
        await Users.UserWarehousesSetAsync(Actor, Key(), op.PublicID, a, true, default);
        Assert.Equal(50001, (await Assert.ThrowsAsync<SqlException>(() => Inventory.InventoryMoveAsync(op.PublicID, Key(), b, p, "Inbound", 10, "Test", default))).Number);
        Assert.Equal(50001, (await Assert.ThrowsAsync<SqlException>(() => Inventory.InventoryMoveAsync(viewer.PublicID, Key(), a, p, "Outbound", 10, "Test", default))).Number);
        var row = await Balance(a, p);
        Assert.Equal(50001, (await Assert.ThrowsAsync<SqlException>(() => Reservations.ReservationsCreateAsync(op.PublicID, Key(), row.InventoryPublicID, Key(), 1, b, default))).Number);
    }

    [Fact]
    public async Task Replay_after_warehouse_permission_removal_is_rejected()
    {
        var (a, _, p) = await SeedAsync();
        var op = await Users.UsersCreateAsync(Actor, Key(), "Test operator", Key(), "TEST_ONLY_NOT_A_LOGIN_HASH", "Operator", default);
        await Users.UserWarehousesSetAsync(Actor, Key(), op.PublicID, a, true, default);
        var key = Key();
        Task<OperationResult> Post() => Inventory.InventoryMoveAsync(op.PublicID, key, a, p, "Outbound", 10, "Test", default);
        await Post();
        await Users.UserWarehousesSetAsync(Actor, Key(), op.PublicID, a, false, default);
        Assert.Equal(50001, (await Assert.ThrowsAsync<SqlException>(Post)).Number);
        Assert.Equal(90, (await Balance(a, p)).OnHandQuantity);
    }

    [Fact]
    public async Task Refresh_reuse_revokes_only_the_compromised_family()
    {
        var user = await Users.UsersCreateAsync(Actor, Key(), "Test sessions", Key(), "TEST_ONLY_NOT_A_LOGIN_HASH", "Viewer", default);
        static string TokenHash() => Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var first = TokenHash(); var other = TokenHash(); var rotated = TokenHash();
        var expires = DateTime.UtcNow.AddDays(1);
        await Auth.AuthCreateSessionAsync(user.PublicID, first, expires, default);
        await Auth.AuthCreateSessionAsync(user.PublicID, other, expires, default);
        Assert.Equal(user.PublicID, (await Auth.AuthRotateSessionAsync(first, rotated, expires, default)).UserPublicID);
        Assert.Equal(50001, (await Assert.ThrowsAsync<SqlException>(() => Auth.AuthRotateSessionAsync(first, TokenHash(), expires, default))).Number);
        Assert.Equal(50001, (await Assert.ThrowsAsync<SqlException>(() => Auth.AuthRotateSessionAsync(rotated, TokenHash(), expires, default))).Number);
        var replacement = TokenHash();
        Assert.Equal(user.PublicID, (await Auth.AuthRotateSessionAsync(other, replacement, expires, default)).UserPublicID);
        await Auth.AuthRevokeSessionAsync(user.PublicID, replacement, default);
        Assert.Equal(50001, (await Assert.ThrowsAsync<SqlException>(() => Auth.AuthRotateSessionAsync(replacement, TokenHash(), expires, default))).Number);
    }
}
