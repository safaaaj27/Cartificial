using System.Security.Claims;
using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Cartificial.Tests;

// A separate database on the real SQL Server. It is created before the tests and deleted after them,
// so the shop's own database is never touched.
public class TestDatabase : IAsyncLifetime
{
    private const string DatabaseName = "CartificialAutomatedTests";
    private readonly DbContextOptions<ApplicationDbContext> _options;

    public TestDatabase()
    {
        // The same user-secrets as the website, but with another database name.
        var secrets = new ConfigurationBuilder().AddUserSecrets<ApplicationDbContext>().Build();
        var connection = new SqlConnectionStringBuilder(secrets.GetConnectionString("DefaultConnection"))
        {
            InitialCatalog = DatabaseName
        };
        _options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection.ConnectionString).Options;
    }

    public async Task InitializeAsync()
    {
        await using var db = NewContext();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = NewContext();
        await db.Database.EnsureDeletedAsync();
    }

    // Every simulated browser request gets its own DbContext, like on the website.
    public ApplicationDbContext NewContext()
    {
        return new ApplicationDbContext(_options);
    }

    // A request sent by this logged-in user.
    public static IHttpContextAccessor NewVisitor(string userId)
    {
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId) }, "Test");
        return new FakeRequest { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } };
    }

    public CheckoutService NewCheckout(ApplicationDbContext db, string userId)
    {
        var request = NewVisitor(userId);
        var pricing = new PricingService();
        var cart = new CartService(db, pricing, new CatalogService(db, pricing), request);
        return new CheckoutService(db, cart, new PaymentService(), NewCurrency());
    }

    public AiAssistantService NewAssistant(ApplicationDbContext db, IAiClient ai,
        IHttpContextAccessor? visitor = null, string currency = CurrencyService.Dollar)
    {
        var pricing = new PricingService();
        return new AiAssistantService(new CatalogService(db, pricing), pricing, ai, NewCurrency(currency), new ChatHistoryService(db, visitor ?? new FakeRequest { HttpContext = new DefaultHttpContext() }),
            new OrderService(db));
    }

    // Prices for a visitor who chose this currency, at 3.31 shekels per dollar.
    public static CurrencyService NewCurrency(string currency = CurrencyService.Dollar, string path = "/")
    {
        var settings = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Currency:ShekelsPerDollar"] = "3.31" }).Build();
        var http = new DefaultHttpContext();
        http.Request.Path = path;
        http.Request.Headers.Cookie = $"{CurrencyService.CookieName}={currency}";
        return new CurrencyService(new FakeRequest { HttpContext = http }, settings);
    }

    // Adds a customer whose cart contains one unit of each product.
    public async Task<string> AddCustomerAsync(params Product[] cartProducts)
    {
        await using var db = NewContext();
        var email = $"{Guid.NewGuid():N}@example.com";
        var user = new ApplicationUser { FullName = "Tamar Katz", Email = email, UserName = email };
        db.Users.Add(user);
        db.Carts.Add(new Cart
        {
            User = user,
            Items = cartProducts.Select(p => new CartItem { ProductId = p.Id, Quantity = 1 }).ToList()
        });
        await db.SaveChangesAsync();
        return user.Id;
    }

    public async Task<Product> AddProductAsync(decimal price, int stock)
    {
        await using var db = NewContext();
        var product = new Product
        {
            Name = $"Desk lamp {Guid.NewGuid():N}",
            Description = "A lamp",
            ImagePath = "/images/lamp.jpg",
            Specifications = "Color: White",
            Price = price,
            Stock = stock,
            Category = new Category { Name = Guid.NewGuid().ToString("N") }
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }

    public async Task<int> StockOfAsync(Product product)
    {
        await using var db = NewContext();
        return await db.Products.Where(p => p.Id == product.Id).Select(p => p.Stock).SingleAsync();
    }

    public async Task<int> OrderCountAsync(string userId)
    {
        await using var db = NewContext();
        return await db.Orders.CountAsync(o => o.UserId == userId);
    }

    public async Task<int> CartItemCountAsync(string userId)
    {
        await using var db = NewContext();
        return await db.CartItems.CountAsync(i => i.Cart.UserId == userId);
    }

    // One database for all test classes. They share it and run one after another.
    [CollectionDefinition("Database")]
    public class DatabaseCollection : ICollectionFixture<TestDatabase>
    {
    }

    private class FakeRequest : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; }
    }
}
