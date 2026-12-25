using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.ViewModels.Admin;

// A new product has the same fields as editing, plus the starting stock.
public class ProductCreateViewModel : ProductEditViewModel
{
    [Required(ErrorMessage = "Enter the stock quantity.")]
    [Range(0, 100000, ErrorMessage = "The stock must be a whole number between 0 and 100,000.")]
    [Display(Name = "Stock quantity")]
    public int? Stock { get; set; }
}
