using System.Security.Claims;
using System.Security.Cryptography;
using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using static Cartificial.Web.Services.Texts;

namespace Cartificial.Web.Services;

// The cart of the current visitor. A logged-in customer's cart is found by user ID,
// a guest's cart by a random ID in a cookie. Prices are never stored in the cart.
// Methods that can fail return an error message, or null on success.
public class CartService
{
    private const string GuestCookie = "Cartificial.Guest";

    private readonly ApplicationDbContext _db;
    private readonly PricingService _pricing;
    private readonly CatalogService _catalog;
    private readonly HttpContext _http;

    public CartService(ApplicationDbContext db, PricingService pricing, CatalogService catalog,
        IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _pricing = pricing;
        _catalog = catalog;
        _http = httpContextAccessor.HttpContext!; // this service is used only during a web request
    }

    public string? UserId => _http.User.FindFirstValue(ClaimTypes.NameIdentifier);

    // The only place that decides whose cart it is. Nobody can ask for a cart by its number.
    private IQueryable<Cart> CurrentCart()
    {
        if (UserId != null)
        {
            return _db.Carts.Where(c => c.UserId == UserId);
        }
        var guestId = _http.Request.Cookies[GuestCookie];
        return _db.Carts.Where(c => c.GuestId != null && c.GuestId == guestId);
    }

    public async Task<CartViewModel> GetCartAsync()
    {
        var lines = from item in CurrentCart().SelectMany(c => c.Items)
                    join priced in _pricing.WithCurrentPrice(_db.Products) on item.ProductId equals priced.Product.Id
                    orderby item.Id
                    select new CartLineViewModel
                    {
                        Id = priced.Product.Id,
                        Name = priced.Product.Name,
                        ImagePath = priced.Product.ImagePath,
                        CategoryName = priced.Product.Category.Name,
                        OriginalPrice = priced.Product.Price,
                        CurrentPrice = priced.CurrentPrice,
                        Stock = priced.Product.Stock,
                        IsAvailable = !priced.Product.IsHidden && !priced.Product.IsDeleted,
                        Quantity = item.Quantity
                    };
        return new CartViewModel { Lines = await lines.ToListAsync() };
    }

    // Buy Now: a "cart" with one product that is never saved, so the real cart is not touched.
    // Returns null if the product does not exist, is hidden or was removed.
    public async Task<CartViewModel?> GetBuyNowAsync(int productId, int quantity)
    {
        var line = await _pricing.WithCurrentPrice(_catalog.VisibleProducts().Where(p => p.Id == productId))
            .Select(p => new CartLineViewModel
            {
                Id = p.Product.Id,
                Name = p.Product.Name,
                ImagePath = p.Product.ImagePath,
                CategoryName = p.Product.Category.Name,
                OriginalPrice = p.Product.Price,
                CurrentPrice = p.CurrentPrice,
                Stock = p.Product.Stock,
                IsAvailable = true,
                Quantity = quantity
            })
            .FirstOrDefaultAsync();
        return line == null ? null : new CartViewModel { Lines = { line } };
    }

    // Adds one unit.
    public async Task<string?> AddAsync(int productId)
    {
        var product = await _catalog.VisibleProducts().AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId);
        if (product == null)
        {
            return T("This product is not available.");
        }
        if (product.Stock == 0)
        {
            return T("{0} is out of stock.", product.Name);
        }

        var cartId = await GetOrCreateCartIdAsync();
        await using var transaction = await _db.Database.BeginTransactionAsync();
        await LockCartAsync(cartId);

        var item = await _db.CartItems.FirstOrDefaultAsync(i => i.CartId == cartId && i.ProductId == productId);
        if (item == null)
        {
            _db.CartItems.Add(new CartItem { CartId = cartId, ProductId = productId, Quantity = 1 });
        }
        else if (item.Quantity < product.Stock)
        {
            item.Quantity++;
        }
        else
        {
            return T("You already have {0} of {1} in your cart, and only {2} are in stock.",
                item.Quantity, product.Name, product.Stock);
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }

    public async Task<string?> SetQuantityAsync(int productId, int quantity)
    {
        if (quantity < 1)
        {
            return T("The quantity must be at least 1. Use Remove to take a product out of the cart.");
        }

        var product = await _catalog.VisibleProducts().AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId);
        if (product == null)
        {
            return T("This product is no longer available.");
        }
        if (quantity > product.Stock)
        {
            return T("Only {0} of {1} are in stock.", product.Stock, product.Name);
        }

        var rows = await CurrentItems(productId)
            .ExecuteUpdateAsync(set => set.SetProperty(i => i.Quantity, quantity));
        return rows == 1 ? null : T("This product is no longer in your cart.");
    }

    // Removing something that is already gone is not an error.
    public Task RemoveAsync(int productId)
    {
        return CurrentItems(productId).ExecuteDeleteAsync();
    }

    // Used by checkout inside its transaction: other changes to this cart must wait.
    public Task LockCurrentCartAsync()
    {
        return _db.Database.ExecuteSqlAsync($"SELECT Id FROM Carts WITH (UPDLOCK) WHERE UserId = {UserId}");
    }

    public Task RemovePurchasedAsync(List<int> productIds)
    {
        return CurrentCart().SelectMany(c => c.Items)
            .Where(i => productIds.Contains(i.ProductId))
            .ExecuteDeleteAsync();
    }

    // Moves the guest cart into the customer's cart. Called right after login or registration.
    public async Task MergeGuestCartAsync(string userId)
    {
        var guestId = _http.Request.Cookies[GuestCookie];
        if (guestId == null)
        {
            return;
        }

        var userCartId = await GetOrCreateUserCartIdAsync(userId);
        await using var transaction = await _db.Database.BeginTransactionAsync();
        await LockCartAsync(userCartId);

        // Locked too: if two logins happen together, the second one finds no guest cart.
        var guestCart = await _db.Carts
            .FromSql($"SELECT * FROM Carts WITH (UPDLOCK) WHERE GuestId = {guestId}")
            .FirstOrDefaultAsync();
        if (guestCart != null)
        {
            var guestItems = await _db.CartItems.Where(i => i.CartId == guestCart.Id)
                .Include(i => i.Product).ToListAsync();
            var userItems = await _db.CartItems.Where(i => i.CartId == userCartId).ToListAsync();

            foreach (var guestItem in guestItems)
            {
                var userItem = userItems.FirstOrDefault(i => i.ProductId == guestItem.ProductId);
                var quantity = guestItem.Quantity + (userItem?.Quantity ?? 0);
                // Not more than the stock, but at least 1. The cart page explains what is out of stock.
                quantity = Math.Max(1, Math.Min(quantity, guestItem.Product.Stock));

                if (userItem == null)
                {
                    _db.CartItems.Add(new CartItem
                    {
                        CartId = userCartId,
                        ProductId = guestItem.ProductId,
                        Quantity = quantity
                    });
                }
                else
                {
                    userItem.Quantity = quantity;
                }
            }

            _db.Carts.Remove(guestCart); // its items are deleted with it
            await _db.SaveChangesAsync();
        }

        await transaction.CommitAsync();
        _http.Response.Cookies.Delete(GuestCookie);
    }

    private IQueryable<CartItem> CurrentItems(int productId)
    {
        return CurrentCart().SelectMany(c => c.Items).Where(i => i.ProductId == productId);
    }

    private async Task<int> GetOrCreateCartIdAsync()
    {
        if (UserId != null)
        {
            return await GetOrCreateUserCartIdAsync(UserId);
        }

        var cart = await CurrentCart().FirstOrDefaultAsync();
        if (cart == null)
        {
            // Always a new random ID made by the server, never a value sent by the browser.
            cart = new Cart { GuestId = RandomNumberGenerator.GetHexString(32) };
            _db.Carts.Add(cart);
            await _db.SaveChangesAsync();

            // HttpOnly, Secure and SameSite are added by the cookie policy in Program.cs.
            _http.Response.Cookies.Append(GuestCookie, cart.GuestId,
                new CookieOptions { Expires = DateTimeOffset.UtcNow.AddDays(30) });
        }
        return cart.Id;
    }

    private async Task<int> GetOrCreateUserCartIdAsync(string userId)
    {
        var cart = await _db.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
        if (cart == null)
        {
            cart = new Cart { UserId = userId };
            _db.Carts.Add(cart);
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Another request created this cart a moment ago (unique index). Use that one.
                _db.Entry(cart).State = EntityState.Detached;
                cart = await _db.Carts.SingleAsync(c => c.UserId == userId);
            }
        }
        return cart.Id;
    }

    // Two requests for the same cart wait for each other, so a double click counts correctly.
    private Task LockCartAsync(int cartId)
    {
        return _db.Database.ExecuteSqlAsync($"SELECT Id FROM Carts WITH (UPDLOCK) WHERE Id = {cartId}");
    }
}
