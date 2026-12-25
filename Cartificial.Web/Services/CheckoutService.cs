using System.Globalization;
using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using static Cartificial.Web.Services.Texts;

namespace Cartificial.Web.Services;

public enum CheckoutOutcome
{
    OrderCreated,
    AlreadyOrdered, // the same checkout was confirmed before
    CannotBuy,      // the cart is empty, or a product is unavailable
    CartChanged,    // the cart is different from what the page showed
    TotalChanged,   // the customer must confirm the new total
    PaymentFailed
}

public class CheckoutResult
{
    public CheckoutOutcome Outcome { get; set; }
    public int OrderId { get; set; }                    // for OrderCreated and AlreadyOrdered
    public string Message { get; set; } = string.Empty; // for the other outcomes
}

public class CheckoutService
{
    private readonly ApplicationDbContext _db;
    private readonly CartService _cart;
    private readonly PaymentService _payment;
    private readonly CurrencyService _currency;

    public CheckoutService(ApplicationDbContext db, CartService cart, PaymentService payment, CurrencyService currency)
    {
        _db = db;
        _cart = cart;
        _payment = payment;
        _currency = currency;
    }

    // What is being bought, with current prices: one product (Buy Now) or the whole cart.
    // Returns null if the Buy Now product is hidden, removed or unknown.
    public async Task<CartViewModel?> LoadAsync(int? buyNowProductId, int buyNowQuantity)
    {
        return buyNowProductId == null
            ? await _cart.GetCartAsync()
            : await _cart.GetBuyNowAsync(buyNowProductId.Value, buyNowQuantity);
    }

    // The current customer's order for this checkout, or null.
    public Task<int?> FindOrderIdAsync(Guid checkoutId)
    {
        return _db.Orders
            .Where(o => o.CheckoutId == checkoutId && o.UserId == _cart.UserId)
            .Select(o => (int?)o.Id)
            .FirstOrDefaultAsync();
    }

    // Fills in the address of the customer's last order, so they do not type it every time.
    public async Task FillLastAddressAsync(CheckoutViewModel form)
    {
        var last = await _db.Orders.AsNoTracking()
            .Where(o => o.UserId == _cart.UserId && o.ShippingStreet != "")
            .OrderByDescending(o => o.CreatedAtUtc)
            .FirstOrDefaultAsync();
        if (last != null)
        {
            form.ShippingName = last.ShippingName;
            form.ShippingPhone = last.ShippingPhone;
            form.ShippingStreet = last.ShippingStreet;
            form.ShippingCity = last.ShippingCity;
            form.ShippingPostalCode = last.ShippingPostalCode;
        }
    }

    public async Task<CheckoutResult> ConfirmAsync(CheckoutViewModel form)
    {
        // Load prices, discounts, visibility and stock again. The browser is not trusted.
        var cart = await LoadAsync(form.BuyNowProductId, form.BuyNowQuantity);

        // Checked after loading: if a double click finished a moment ago, the cart is already
        // empty, and the customer must see the order instead of "your cart is empty".
        var existingOrderId = await FindOrderIdAsync(form.CheckoutId);
        if (existingOrderId != null)
        {
            return new CheckoutResult { Outcome = CheckoutOutcome.AlreadyOrdered, OrderId = existingOrderId.Value };
        }

        var problem = FindProblem(cart);
        if (problem != null)
        {
            return Failed(CheckoutOutcome.CannotBuy, problem);
        }

        // For example, the cart was changed in another tab. The total alone could be the same by chance.
        if (cart!.Summary != form.DisplayedItems)
        {
            return Failed(CheckoutOutcome.CartChanged,
                T("Your cart has changed since this page was opened. You were not charged. Check the products and confirm again."));
        }

        if (cart.Total != form.DisplayedTotal)
        {
            return Failed(CheckoutOutcome.TotalChanged,
                T("The total has changed from {0} to {1}. You were not charged. Check the new total and confirm again.",
                    _currency.Show(form.DisplayedTotal), _currency.Show(cart.Total)));
        }

        var paymentError = _payment.Pay(form.CardNumber);
        if (paymentError != null)
        {
            return Failed(CheckoutOutcome.PaymentFailed, paymentError);
        }

        return await SaveOrderAsync(form, cart);
    }

    // Everything here happens completely or not at all.
    private async Task<CheckoutResult> SaveOrderAsync(CheckoutViewModel form, CartViewModel cart)
    {
        // Always the same product order, so two checkouts cannot wait for each other forever (deadlock).
        var lines = cart.Lines.OrderBy(l => l.Id).ToList();

        // Leaving this method without Commit cancels every change.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        await _cart.LockCurrentCartAsync();

        var order = new Order
        {
            UserId = _cart.UserId!,
            CheckoutId = form.CheckoutId,
            CreatedAtUtc = DateTime.UtcNow,
            Status = OrderStatus.Pending,
            Total = cart.Total,
            Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
            ShippingName = form.ShippingName.Trim(),
            ShippingPhone = form.ShippingPhone.Trim(),
            ShippingStreet = form.ShippingStreet.Trim(),
            ShippingCity = form.ShippingCity.Trim(),
            ShippingPostalCode = form.ShippingPostalCode?.Trim(),
            Items = lines.Select(l => new OrderItem
            {
                ProductId = l.Id,
                Quantity = l.Quantity,
                ProductName = l.Name, // a copy, so later changes do not affect this order
                OriginalUnitPrice = l.OriginalPrice,
                PaidUnitPrice = l.CurrentPrice
            }).ToList()
        };
        _db.Orders.Add(order);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // The unique index refused a second order with this CheckoutId (double click).
            await transaction.RollbackAsync();
            var existingOrderId = await FindOrderIdAsync(form.CheckoutId);
            return existingOrderId != null
                ? new CheckoutResult { Outcome = CheckoutOutcome.AlreadyOrdered, OrderId = existingOrderId.Value }
                : Failed(CheckoutOutcome.CannotBuy, T("The order could not be saved. You were not charged. Please start checkout again."));
        }

        foreach (var line in lines)
        {
            // One UPDATE checks and reduces the stock together. If two customers want the last unit,
            // the database runs one UPDATE first, and the second one finds Stock = 0.
            var rows = await _db.Products
                .Where(p => p.Id == line.Id && p.Stock >= line.Quantity && !p.IsHidden && !p.IsDeleted)
                .ExecuteUpdateAsync(set => set.SetProperty(p => p.Stock, p => p.Stock - line.Quantity));
            if (rows == 0)
            {
                await transaction.RollbackAsync(); // also cancels the order
                return Failed(CheckoutOutcome.CannotBuy, NotAvailable(line));
            }
        }

        if (form.BuyNowProductId == null)
        {
            await _cart.RemovePurchasedAsync(lines.Select(l => l.Id).ToList());
        }

        await transaction.CommitAsync();
        return new CheckoutResult { Outcome = CheckoutOutcome.OrderCreated, OrderId = order.Id };
    }

    // Why this cannot be bought, or null.
    private static string? FindProblem(CartViewModel? cart)
    {
        if (cart == null)
        {
            return T("This product is no longer available. You were not charged.");
        }
        if (cart.Lines.Count == 0)
        {
            return T("Your cart is empty. Add a product before checkout.");
        }
        if (cart.Lines.Any(l => l.Quantity < 1))
        {
            return T("The quantity must be at least 1.");
        }
        var line = cart.Lines.FirstOrDefault(l => l.Problem != null);
        return line == null ? null : NotAvailable(line);
    }

    private static string NotAvailable(CartLineViewModel line)
    {
        return T("{0} is no longer available in this quantity. You were not charged and nothing was ordered.", line.Name);
    }

    private static CheckoutResult Failed(CheckoutOutcome outcome, string message)
    {
        return new CheckoutResult { Outcome = outcome, Message = message };
    }
}
