using static Cartificial.Web.Services.Texts;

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
                return T("This product is no longer available. Remove it to continue.");
            }
            if (Stock == 0)
            {
                return T("This product is out of stock. Remove it to continue.");
            }
            return Quantity > Stock ? T("Only {0} left in stock. Lower the quantity to continue.", Stock) : null;
        }
    }
}

public class CartViewModel
{
    public List<CartLineViewModel> Lines { get; set; } = new();

    // Products that are no longer available are not counted.
    public decimal TotalDiscount => Lines.Where(l => l.IsAvailable).Sum(l => l.LineDiscount);
    public decimal Total => Lines.Where(l => l.IsAvailable).Sum(l => l.LineTotal);

    // Products and quantities as a short text, for example "3x1,7x2" (product 3 once, product 7 twice).
    public string Summary => string.Join(',', Lines.OrderBy(l => l.Id).Select(l => $"{l.Id}x{l.Quantity}"));

    public bool HasProblems => Lines.Any(l => l.Problem != null);
}
