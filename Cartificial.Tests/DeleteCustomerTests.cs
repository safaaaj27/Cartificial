using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Tests;

[Collection("Database")]
public class DeleteCustomerTests
{
    private readonly TestDatabase _database;

    public DeleteCustomerTests(TestDatabase database)
    {
        _database = database;
    }

    // A customer with a cart, a chat and a review, and an order if a status is given.
    private async Task<string> AddCustomerAsync(OrderStatus? status)
    {
        var product = await _database.AddProductAsync(price: 40, stock: 3);
        var userId = await _database.AddCustomerAsync(product);
        await using var db = _database.NewContext();
        db.ChatMessages.Add(new ChatMessage { UserId = userId, Question = "Hi", AnswerType = "answer", AnswerText = "Hello" });
        db.Reviews.Add(new Review { UserId = userId, ProductId = product.Id, Rating = 5 });
        if (status != null)
        {
            db.Orders.Add(new Order
            {
                UserId = userId, CheckoutId = Guid.NewGuid(), Status = status.Value, Total = 40,
                ShippingName = "Tamar Katz", ShippingStreet = "1 Test Street", ShippingCity = "Haifa", ShippingPhone = "050-555-0199",
                Items = { new OrderItem { ProductId = product.Id, Quantity = 1, ProductName = product.Name, OriginalUnitPrice = 40, PaidUnitPrice = 40 } }
            });
        }
        await db.SaveChangesAsync();
        return userId;
    }

    private async Task<bool> DeleteAsync(string userId)
    {
        await using var db = _database.NewContext();
        return await new CustomerService(db).DeleteAsync(userId);
    }

    private async Task AssertNothingPersonalIsLeftAsync(string userId)
    {
        await using var db = _database.NewContext();
        Assert.False(await db.Carts.AnyAsync(c => c.UserId == userId));
        Assert.False(await db.ChatMessages.AnyAsync(m => m.UserId == userId));
        Assert.False(await db.Reviews.AnyAsync(r => r.UserId == userId));
    }

    [Fact]
    public async Task WithoutOrders_TheAccountIsGone()
    {
        var userId = await AddCustomerAsync(status: null);

        Assert.True(await DeleteAsync(userId));

        await using var db = _database.NewContext();
        Assert.False(await db.Users.AnyAsync(u => u.Id == userId));
        await AssertNothingPersonalIsLeftAsync(userId);
    }

    [Theory]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public async Task WithFinishedOrders_TheOrderStays_WithoutPersonalData(OrderStatus status)
    {
        var userId = await AddCustomerAsync(status);
        await using var db = _database.NewContext();
        var orderId = await db.Orders.Where(o => o.UserId == userId).Select(o => o.Id).SingleAsync();

        Assert.True(await DeleteAsync(userId));

        Assert.False(await db.Users.AnyAsync(u => u.Id == userId));
        var order = await db.Orders.Include(o => o.Items).SingleAsync(o => o.Id == orderId);
        Assert.Equal(40, order.Total);
        Assert.Single(order.Items);
        Assert.Equal("", order.ShippingName + order.ShippingStreet + order.ShippingCity + order.ShippingPhone);
        Assert.Null(order.UserId);
        Assert.Equal(CustomerService.DeletedName, (await new OrderService(db).GetAllAsync(null)).Single(o => o.Id == orderId).CustomerName);
        await AssertNothingPersonalIsLeftAsync(userId);
    }

    [Theory]
    [InlineData(OrderStatus.Pending)]
    [InlineData(OrderStatus.Processing)]
    [InlineData(OrderStatus.Shipped)]
    public async Task WithAnOpenOrder_NothingIsDeleted(OrderStatus status)
    {
        var userId = await AddCustomerAsync(status);

        Assert.False(await DeleteAsync(userId));

        await using var db = _database.NewContext();
        Assert.NotNull((await db.Users.SingleAsync(u => u.Id == userId)).Email);
        Assert.True(await db.Carts.AnyAsync(c => c.UserId == userId));
    }
}
