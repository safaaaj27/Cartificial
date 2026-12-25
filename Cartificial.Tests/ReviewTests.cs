using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Tests;

[Collection("Database")]
public class ReviewTests
{
    private readonly TestDatabase _database;

    public ReviewTests(TestDatabase database)
    {
        _database = database;
    }

    private async Task<(int ProductId, string UserId)> AddOrderAsync(OrderStatus status)
    {
        var product = await _database.AddProductAsync(price: 40, stock: 3);
        var userId = await _database.AddCustomerAsync();
        await using var db = _database.NewContext();
        db.Orders.Add(new Order
        {
            UserId = userId, CheckoutId = Guid.NewGuid(), CreatedAtUtc = DateTime.UtcNow, Status = status, Total = 40,
            Items = { new OrderItem { ProductId = product.Id, Quantity = 1, ProductName = product.Name, OriginalUnitPrice = 40, PaidUnitPrice = 40 } }
        });
        await db.SaveChangesAsync();
        return (product.Id, userId);
    }

    private async Task<bool> SaveAsync(int productId, string userId, int rating, string? comment = null)
    {
        await using var db = _database.NewContext();
        return await new ReviewService(db).SaveAsync(productId, userId, rating, comment);
    }

    [Theory]
    [InlineData(OrderStatus.Pending, false)]
    [InlineData(OrderStatus.Processing, false)]
    [InlineData(OrderStatus.Shipped, false)]
    [InlineData(OrderStatus.Delivered, true)]
    [InlineData(OrderStatus.Cancelled, false)]
    public async Task OnlyADeliveredOrder_AllowsAReview(OrderStatus status, bool expected)
    {
        var (productId, userId) = await AddOrderAsync(status);

        Assert.Equal(expected, await SaveAsync(productId, userId, 5));

        await using var db = _database.NewContext();
        Assert.Equal(expected ? 1 : 0, await db.Reviews.CountAsync(r => r.ProductId == productId));
    }

    [Fact]
    public async Task SomeoneElsesOrder_OrAnotherProduct_DoesNotAllowAReview()
    {
        var (productId, userId) = await AddOrderAsync(OrderStatus.Delivered);
        var (otherProductId, stranger) = await AddOrderAsync(OrderStatus.Delivered);

        Assert.False(await SaveAsync(productId, stranger, 1));
        Assert.False(await SaveAsync(otherProductId, userId, 1));
    }

    [Fact]
    public async Task SecondReview_ChangesTheFirst()
    {
        var (productId, userId) = await AddOrderAsync(OrderStatus.Delivered);

        await SaveAsync(productId, userId, 2, "Too dark");
        await SaveAsync(productId, userId, 4, "  Better with a new bulb ");

        await using var db = _database.NewContext();
        var page = await new ReviewService(db).GetAsync(productId, userId);
        var review = Assert.Single(page.Reviews);
        Assert.Equal((4, "Better with a new bulb"), (review.Rating, review.Comment));
        Assert.Equal("Tamar K.", review.ShortName);
        Assert.Equal(4, page.Average);
        Assert.True(page.HasReviewed);
        Assert.False((await new ReviewService(db).GetAsync(productId, null)).CanReview); // a guest
    }

    [Fact]
    public async Task ManyClicksAtTheSameMoment_SaveOneReview()
    {
        for (var round = 0; round < 10; round++)
        {
            var (productId, userId) = await AddOrderAsync(OrderStatus.Delivered);

            var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Task.Run(() => SaveAsync(productId, userId, 5))));

            Assert.All(results, Assert.True);
            await using var db = _database.NewContext();
            Assert.Equal(1, await db.Reviews.CountAsync(r => r.ProductId == productId));
        }
    }

    [Fact]
    public async Task Delete_RemovesOnlyTheOwnReview()
    {
        var (productId, userId) = await AddOrderAsync(OrderStatus.Delivered);
        var (_, stranger) = await AddOrderAsync(OrderStatus.Delivered);
        await SaveAsync(productId, userId, 5);
        await using var db = _database.NewContext();
        var service = new ReviewService(db);

        await service.DeleteAsync(productId, stranger);
        Assert.Single((await service.GetAsync(productId, userId)).Reviews);

        await service.DeleteAsync(productId, userId);
        Assert.Empty((await service.GetAsync(productId, userId)).Reviews);
    }
}
