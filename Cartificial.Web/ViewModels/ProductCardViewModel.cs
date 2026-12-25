namespace Cartificial.Web.ViewModels;

// What one product shows in the catalog.
public class ProductCardViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal OriginalPrice { get; set; }
    public decimal CurrentPrice { get; set; }
    public int Stock { get; set; }

    public bool IsOnSale => CurrentPrice < OriginalPrice;
    public bool IsInStock => Stock > 0;
}
