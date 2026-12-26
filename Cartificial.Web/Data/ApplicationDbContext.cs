using Cartificial.Web.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Data;

// IdentityDbContext adds the user and role tables (AspNetUsers, AspNetRoles...).
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Discount> Discounts => Set<Discount>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // All money columns become decimal(18,2).
        builder.Properties<decimal>().HavePrecision(18, 2);
    }

    // Rules enforced by the database itself, even if our C# code has a bug.
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Category>().HasIndex(c => c.Name).IsUnique();

        builder.Entity<Product>(product =>
        {
            product.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Products_Price", "[Price] > 0");
                t.HasCheckConstraint("CK_Products_Stock", "[Stock] >= 0");
            });
            // Restrict: a category that still contains products cannot be deleted.
            product.HasOne(p => p.Category).WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Discount>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_Discounts_Price", "[DiscountedPrice] > 0");
            t.HasCheckConstraint("CK_Discounts_Dates",
                "[EndsAtUtc] > [StartsAtUtc] AND [EndsAtUtc] <= DATEADD(day, 7, [StartsAtUtc])");
        });

        builder.Entity<Cart>(cart =>
        {
            cart.ToTable(t => t.HasCheckConstraint("CK_Carts_Owner",
                "([UserId] IS NULL AND [GuestId] IS NOT NULL) OR ([UserId] IS NOT NULL AND [GuestId] IS NULL)"));
            cart.HasIndex(c => c.UserId).IsUnique();
            cart.HasIndex(c => c.GuestId).IsUnique();
            cart.HasOne(c => c.User).WithMany()
                .HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CartItem>(item =>
        {
            item.ToTable(t => t.HasCheckConstraint("CK_CartItems_Quantity", "[Quantity] > 0"));
            // One row per product in each cart.
            item.HasIndex(i => new { i.CartId, i.ProductId }).IsUnique();
        });

        builder.Entity<Order>(order =>
        {
            order.HasIndex(o => o.CheckoutId).IsUnique();
            // Store "Shipped" instead of 2, so the table is easy to read.
            order.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            order.HasOne(o => o.User).WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.SetNull); // deleting a user keeps the orders
        });

        builder.Entity<OrderItem>(item =>
        {
            item.ToTable(t => t.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0"));
            item.HasOne(i => i.Product).WithMany()
                .HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Review>(review =>
        {
            review.ToTable(t => t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5"));
            // One review per customer for each product.
            review.HasIndex(r => new { r.ProductId, r.UserId }).IsUnique();
        });

        builder.Entity<ChatMessage>(message =>
        {
            message.ToTable(t => t.HasCheckConstraint("CK_ChatMessages_Owner",
                "([UserId] IS NULL AND [GuestId] IS NOT NULL) OR ([UserId] IS NOT NULL AND [GuestId] IS NULL)"));
            message.HasIndex(m => m.GuestId);
            message.HasOne(m => m.User).WithMany()
                .HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
