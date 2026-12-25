using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.ViewModels;

public enum AvailabilityFilter
{
    [Display(Name = "All products")] All,
    [Display(Name = "In stock")] InStock,
    [Display(Name = "Out of stock")] OutOfStock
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
    public string? Search { get; set; }

    [Display(Name = "Category")]
    public int? CategoryId { get; set; }

    [Display(Name = "Minimum price")]
    [Range(0, 1000000, ErrorMessage = "The minimum price must be between 0 and 1,000,000.")]
    public decimal? MinPrice { get; set; }

    [Display(Name = "Maximum price")]
    [Range(0, 1000000, ErrorMessage = "The maximum price must be between 0 and 1,000,000.")]
    public decimal? MaxPrice { get; set; }

    public AvailabilityFilter Availability { get; set; }

    [Display(Name = "On sale only")]
    public bool OnSale { get; set; }

    [Display(Name = "Sort by")]
    public CatalogSort Sort { get; set; }

    // A rule that needs two fields together.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinPrice > MaxPrice)
        {
            yield return new ValidationResult("The minimum price cannot be higher than the maximum price.",
                new[] { nameof(MinPrice) });
        }
    }
}
