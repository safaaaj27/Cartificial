using Cartificial.Web.Models;

namespace Cartificial.Web.ViewModels;

public class CatalogViewModel
{
    public CatalogFilterViewModel Filter { get; set; } = new();
    public List<Category> Categories { get; set; } = new();

    // null = the filters are invalid, so no search was done.
    public List<ProductCardViewModel>? Products { get; set; }

    // The search after fixing spelling mistakes. null = nothing was fixed.
    public string? CorrectedSearch { get; set; }
}
