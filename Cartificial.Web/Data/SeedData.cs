using Cartificial.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Data;

// Creates the demo database. Called from Program.cs in development only.
public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services, bool reset)
    {
        // The DbContext is a "scoped" service, so outside a web request we create a scope.
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (reset)
        {
            await db.Database.EnsureDeletedAsync();
        }

        await db.Database.MigrateAsync(); // creates or updates the tables

        if (await db.Users.AnyAsync())
        {
            return; // already seeded
        }

        // One transaction: if any step fails, nothing is saved and the next start tries again.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var customers = await AddUsersAsync(scope.ServiceProvider);
        var products = await AddProductsAsync(db);
        await AddDiscountsAsync(db, products);
        await AddOrdersAsync(db, products, customers);
        await transaction.CommitAsync();
    }

    private static async Task<List<ApplicationUser>> AddUsersAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();

        Check(await roleManager.CreateAsync(new IdentityRole(Roles.Administrator)));
        Check(await roleManager.CreateAsync(new IdentityRole(Roles.Customer)));

        async Task<ApplicationUser> AddUser(string fullName, string email, string role, string passwordSetting)
        {
            var password = configuration[passwordSetting]
                ?? throw new InvalidOperationException($"Setting '{passwordSetting}' is missing.");
            var user = new ApplicationUser
            {
                FullName = fullName,
                UserName = email,
                Email = email,
                EmailConfirmed = true // demo accounts do not need a code
            };
            Check(await userManager.CreateAsync(user, password)); // Identity hashes the password
            Check(await userManager.AddToRoleAsync(user, role));
            return user;
        }

        // A real address can be set in user-secrets, so it is not in git.
        var adminEmail = configuration["DemoAccounts:AdminEmail"] ?? "admin@cartificial.example";
        await AddUser("Yael Mizrahi", adminEmail, Roles.Administrator, "DemoAccounts:AdminPassword");

        const string customerPassword = "DemoAccounts:CustomerPassword";
        return new List<ApplicationUser>
        {
            await AddUser("Noa Levi", "noa.levi@example.com", Roles.Customer, customerPassword),
            await AddUser("Daniel Cohen", "daniel.cohen@example.com", Roles.Customer, customerPassword),
            await AddUser("Maya Haddad", "maya.haddad@example.com", Roles.Customer, customerPassword),
            await AddUser("Omar Khalil", "omar.khalil@example.com", Roles.Customer, customerPassword)
        };
    }

    private static async Task<List<Product>> AddProductsAsync(ApplicationDbContext db)
    {
        var categories = SeedProducts.CreateCategories();
        var products = SeedProducts.CreateProducts(categories);
        db.Categories.AddRange(categories);
        db.Products.AddRange(products);
        await db.SaveChangesAsync();
        return products;
    }

    private static async Task AddDiscountsAsync(ApplicationDbContext db, List<Product> products)
    {
        // Dates are relative to today, and 7 days is the longest discount allowed.
        var start = DateTime.UtcNow;

        void Add(string productName, decimal discountedPrice)
        {
            db.Discounts.Add(new Discount
            {
                Product = products.Single(p => p.Name == productName),
                DiscountedPrice = discountedPrice,
                StartsAtUtc = start,
                EndsAtUtc = start.AddDays(7)
            });
        }

        Add("Apple MacBook Air 13 (M3)", 899m);
        Add("Samsung Galaxy S24", 599m);
        Add("Sony WH-1000XM4", 219m);
        Add("Amazon Kindle Paperwhite (11th generation)", 109m);
        await db.SaveChangesAsync();
    }

    private static async Task AddOrdersAsync(ApplicationDbContext db, List<Product> products,
        List<ApplicationUser> customers)
    {
        // Invented addresses, in the same order as the customers.
        var addresses = new[]
        {
            (Phone: "050-555-0101", Street: "12 Herzl Street", City: "Haifa"),
            (Phone: "050-555-0102", Street: "8 Dizengoff Street", City: "Tel Aviv"),
            (Phone: "050-555-0103", Street: "25 Ben Gurion Avenue", City: "Haifa"),
            (Phone: "050-555-0104", Street: "3 Paulus HaShishi Street", City: "Nazareth")
        };

        void Add(int customer, int daysAgo, OrderStatus status, params (string Name, int Quantity)[] lines)
        {
            var items = lines.Select(line =>
            {
                var product = products.Single(p => p.Name == line.Name);
                return new OrderItem
                {
                    Product = product,
                    Quantity = line.Quantity,
                    ProductName = product.Name,
                    OriginalUnitPrice = product.Price,
                    PaidUnitPrice = product.Price
                };
            }).ToList();

            db.Orders.Add(new Order
            {
                User = customers[customer],
                CheckoutId = Guid.NewGuid(),
                CreatedAtUtc = DateTime.UtcNow.AddDays(-daysAgo),
                Status = status,
                ShippingName = customers[customer].FullName,
                ShippingPhone = addresses[customer].Phone,
                ShippingStreet = addresses[customer].Street,
                ShippingCity = addresses[customer].City,
                Items = items,
                Total = items.Sum(i => i.PaidUnitPrice * i.Quantity)
            });
        }

        // Past orders make "sort by popularity" meaningful.
        Add(0, 60, OrderStatus.Delivered, ("ASUS Vivobook 15", 1), ("Logitech K380 Keyboard", 2));
        Add(1, 52, OrderStatus.Delivered, ("Apple iPhone 15", 1), ("Apple AirPods Pro (2nd generation)", 1));
        Add(2, 45, OrderStatus.Delivered, ("Raspberry Pi 4 Model B (4 GB)", 4));
        Add(3, 38, OrderStatus.Delivered, ("Sony WH-1000XM4", 1), ("JBL Flip 5 Bluetooth Speaker", 2));
        Add(0, 30, OrderStatus.Delivered, ("Amazon Kindle Paperwhite (11th generation)", 2));
        Add(1, 21, OrderStatus.Delivered, ("Logitech K380 Keyboard", 3), ("Logitech MX Master 3 Mouse", 2));
        Add(2, 12, OrderStatus.Shipped, ("Samsung Galaxy A54 5G", 1), ("Samsung T7 Portable SSD 1 TB", 1));
        Add(3, 6, OrderStatus.Shipped, ("Apple iPad (10th generation)", 1));
        Add(0, 3, OrderStatus.Processing, ("Xbox Wireless Controller", 2));
        Add(2, 1, OrderStatus.Pending, ("Apple AirPods Pro (2nd generation)", 1));
        await db.SaveChangesAsync();
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
