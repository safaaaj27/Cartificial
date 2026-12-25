namespace Cartificial.Web.ViewModels;

// One product in the cart, with its price right now.
public class CartLineViewModel : ProductCardViewModel
{
    public int Quantity { get; set; }
    public bool IsAvailable { get; set; } // false = hidden or removed by the admin

    public decimal LineDiscount => (OriginalPrice - CurrentPrice) * Quantity;
    public decimal LineTotal => CurrentPrice * Quantity;

    // Why this line cannot be bought now, or null if everything is fine.
    public string? Problem
    {
        get
        {
            if (!IsAvailable)
            {
                return "This product is no longer available. Remove it to continue.";
            }
            if (Stock == 0)
            {
                return "This product is out of stock. Remove it to continue.";
            }
            return Quantity > Stock ? $"Only {Stock} left in stock. Lower the quantity to continue." : null;
        }
    }
}

public class CartViewModel
{
    public List<CartLineViewModel> Lines { get; set; } = new();

    // Products that are no longer available are not counted.
    public decimal TotalDiscount => Lines.Where(l => l.IsAvailable).Sum(l => l.LineDiscount);
    public decimal Total => Lines.Where(l => l.IsAvailable).Sum(l => l.LineTotal);

    public bool HasProblems => Lines.Any(l => l.Problem != null);
}

public class CheckoutViewModel
{
    public CartViewModel Cart { get; set; } = new();

    // Filled only for Buy Now. Empty means the whole cart.
    public int? BuyNowProductId { get; set; }
}
