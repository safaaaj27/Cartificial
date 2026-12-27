using Cartificial.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Tests;

[Collection("Database")]
public class SpellingTests
{
    private static readonly string[] Words = { "Samsung", "Sony", "Laptops", "Headphones", "iPhone", "iPhone 15", "S24" };
    private readonly TestDatabase _database;

    public SpellingTests(TestDatabase database)
    {
        _database = database;
    }

    [Theory]
    [InlineData("samsong", "Samsung")]
    [InlineData("snoy", "Sony")]
    [InlineData("labtops", "Laptops")]
    [InlineData("hedfones", "Headphones")]
    [InlineData("ihpone", "iPhone")]
    [InlineData("iphone15", "iPhone 15")]
    [InlineData("S25", null)] // another model, not a mistake
    [InlineData("iphone16", null)]
    [InlineData("banana", null)]
    [InlineData("tv", null)]
    public void FindClosest_FixesMistakes_ButDoesNotGuess(string typed, string? expected)
    {
        Assert.Equal(expected, Spelling.FindClosest(typed, Words));
    }

    [Fact]
    public async Task CorrectSearch_UsesOnlyVisibleProducts()
    {
        var product = await _database.AddProductAsync(price: 10, stock: 1);
        await using var db = _database.NewContext();
        await db.Products.Where(p => p.Id == product.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.Name, "Quadrophonic"));
        var catalog = new CatalogService(db, new PricingService());

        Assert.Equal("Quadrophonic", await catalog.CorrectSearchAsync("quadrofonik"));
        Assert.Null(await catalog.CorrectSearchAsync("quadro")); // part of the name is not a mistake
        Assert.Null(await catalog.CorrectSearchAsync(null));

        await db.Products.Where(p => p.Id == product.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.IsHidden, true));
        Assert.Null(await catalog.CorrectSearchAsync("quadrofonik"));
    }
}
