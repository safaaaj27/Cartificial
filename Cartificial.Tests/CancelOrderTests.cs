using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Tests;

[Collection("Database")]
public class CancelOrderTests
{
    private readonly TestDatabase _database;

    public CancelOrderTests(TestDatabase database)
    {
        _database = database;
    }

    // An order of 2 units. The product has 3 units left.
    private async Task<(Product Product, string UserId, int OrderId)> AddOrderAsync(OrderStatus status)
    {
        var product = await _database.AddProductAsync(price: 40, stock: 3);
        var userId = await _database.AddCustomerAsync();
        await using var db = _database.NewContext();
        var order = new Order
        {
            UserId = userId, CheckoutId = Guid.NewGuid(), CreatedAtUtc = DateTime.UtcNow, Status = status, Total = 80,
            Items = { new OrderItem { ProductId = product.Id, Quantity = 2, ProductName = product.Name, OriginalUnitPrice = 40, PaidUnitPrice = 40 } }
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return (product, userId, order.Id);
    }

    private Task<bool> CancelAsync(int orderId, string userId)
    {
        return Task.Run(async () =>
        {
            await using var db = _database.NewContext();
            return await new OrderService(db).CancelAsync(orderId, userId);
        });
    }

    [Theory]
    [InlineData(OrderStatus.Pending, true)]
    [InlineData(OrderStatus.Processing, true)]
    [InlineData(OrderStatus.Shipped, false)]
    [InlineData(OrderStatus.Delivered, false)]
    [InlineData(OrderStatus.Cancelled, false)]
    public async Task Cancel_WorksOnlyBeforeShipping(OrderStatus status, bool expected)
    {
        var (product, userId, orderId) = await AddOrderAsync(status);

        Assert.Equal(expected, await CancelAsync(orderId, userId));
        Assert.Equal(expected ? 5 : 3, await _database.StockOfAsync(product));
    }

    [Fact]
    public async Task SomeoneElsesOrder_IsNotCancelled()
    {
        var (product, _, orderId) = await AddOrderAsync(OrderStatus.Pending);
        var stranger = await _database.AddCustomerAsync();

        Assert.False(await CancelAsync(orderId, stranger));
        Assert.Equal(3, await _database.StockOfAsync(product));
    }

    [Fact]
    public async Task ManyClicksAtTheSameMoment_ReturnTheStockOnce()
    {
        for (var round = 0; round < 10; round++)
        {
            var (product, userId, orderId) = await AddOrderAsync(OrderStatus.Pending);

            var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => CancelAsync(orderId, userId)));

            Assert.Equal(1, results.Count(cancelled => cancelled));
            Assert.Equal(5, await _database.StockOfAsync(product));
        }
    }

    [Fact]
    public async Task ChangingTheStatusTwice_CountsOnce_SoOnlyOneEmailIsSent()
    {
        var (_, _, orderId) = await AddOrderAsync(OrderStatus.Pending);
        await using var db = _database.NewContext();

        Assert.True(await new OrderService(db).SetStatusAsync(orderId, OrderStatus.Shipped));
        Assert.False(await new OrderService(db).SetStatusAsync(orderId, OrderStatus.Shipped));
    }

    [Fact]
    public async Task Administrator_CannotReopenACancelledOrder()
    {
        var (_, _, orderId) = await AddOrderAsync(OrderStatus.Cancelled);
        await using var db = _database.NewContext();

        Assert.False(await new OrderService(db).SetStatusAsync(orderId, OrderStatus.Pending));
        Assert.Equal(OrderStatus.Cancelled, await db.Orders.Where(o => o.Id == orderId).Select(o => o.Status).SingleAsync());
    }
}
