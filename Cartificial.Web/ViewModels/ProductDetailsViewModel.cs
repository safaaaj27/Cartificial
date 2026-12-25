namespace Cartificial.Web.ViewModels;

// The details page shows everything from the card, and more.
public class ProductDetailsViewModel : ProductCardViewModel
{
    public int CategoryId { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Specifications { get; set; } = string.Empty;
    public DateTime? DiscountEndsAtUtc { get; set; }
    public ProductReviewsViewModel Reviews { get; set; } = new(); // filled only for the details page

    // "RAM: 16 GB" becomes Key = "RAM", Value = "16 GB".
    public List<KeyValuePair<string, string>> SpecificationRows()
    {
        var rows = new List<KeyValuePair<string, string>>();
        foreach (var line in Specifications.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split(':', 2, StringSplitOptions.TrimEntries); // only the first colon separates
            rows.Add(new KeyValuePair<string, string>(parts[0], parts.Length > 1 ? parts[1] : string.Empty));
        }
        return rows;
    }
}
