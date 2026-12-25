using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.ViewModels.Admin;

public class StockPageViewModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Stock { get; set; }
}

// New units arrived.
public class RestockViewModel
{
    [Required(ErrorMessage = "Enter how many units to add.")]
    [Range(1, 10000, ErrorMessage = "Add between 1 and 10,000 units.")]
    public int? Quantity { get; set; }
}

// The number was wrong, for example after counting the shelf.
public class CorrectStockViewModel
{
    [Required(ErrorMessage = "Enter the correct stock quantity.")]
    [Range(0, 100000, ErrorMessage = "The stock must be a whole number between 0 and 100,000.")]
    public int? NewStock { get; set; }

    // The number the admin saw. If it changed since then, the correction is refused.
    public int ExpectedStock { get; set; }
}
