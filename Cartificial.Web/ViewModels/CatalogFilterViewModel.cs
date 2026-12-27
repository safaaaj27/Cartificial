using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using static Cartificial.Web.Services.Texts;

namespace Cartificial.Web.ViewModels;

public enum AvailabilityFilter
{
    [Display(Name = "All products")] All,
    [Display(Name = "In stock")] InStock,
    [Display(Name = "Out of Stock")] OutOfStock
}

public enum CatalogSort
{
    [Display(Name = "Name")] Name,
    [Display(Name = "Price: low to high")] PriceLowToHigh,
    [Display(Name = "Price: high to low")] PriceHighToLow,
    [Display(Name = "Most popular")] Popularity,
    [Display(Name = "Newest")] Newest
}

// Everything the shopper can choose. The values come from the address (query string).
public class CatalogFilterViewModel : IValidatableObject
{
    [StringLength(100, ErrorMessage = "The search can have at most 100 characters.")]
    [Display(Name = "Search")]
    public string? Search { get; set; }

    [Display(Name = "Category")]
    public int? CategoryId { get; set; }

    [Display(Name = "Minimum price")]
    [Range(0, 1000000, ErrorMessage = "The minimum price must be between 0 and 1,000,000.")]
    public decimal? MinPrice { get; set; }

    [Display(Name = "Maximum price")]
    [Range(0, 1000000, ErrorMessage = "The maximum price must be between 0 and 1,000,000.")]
    public decimal? MaxPrice { get; set; }

    [Display(Name = "Availability")]
    public AvailabilityFilter Availability { get; set; }

    [Display(Name = "On sale only")]
    public bool OnSale { get; set; }

    // The prices above are in the visitor's currency. Set by the controller, never by the browser. 1 = dollars.
    [BindNever]
    public decimal Rate { get; set; } = 1;

    [Display(Name = "Sort by")]
    public CatalogSort Sort { get; set; }

    // Shown on the Filters button, so a closed bar does not hide that filters are on.
    public int ActiveFilters => new[]
    {
        CategoryId != null, MinPrice != null, MaxPrice != null, Availability != AvailabilityFilter.All, OnSale
    }.Count(isOn => isOn);

    // A rule that needs two fields together.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinPrice > MaxPrice)
        {
            yield return new ValidationResult(T("The minimum price cannot be higher than the maximum price."),
                new[] { nameof(MinPrice) });
        }
    }
}
