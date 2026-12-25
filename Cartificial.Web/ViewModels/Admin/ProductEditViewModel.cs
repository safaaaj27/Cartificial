using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.ViewModels.Admin;

// There is no Stock here on purpose: saving an old form could overwrite
// a sale that happened in the meantime. Stock has its own page.
public class ProductEditViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Enter a product name.")]
    [StringLength(120, ErrorMessage = "The name can have at most 120 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a description.")]
    [StringLength(2000, ErrorMessage = "The description can have at most 2000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a category.")]
    [Display(Name = "Category")]
    public int? CategoryId { get; set; }

    [Required(ErrorMessage = "Enter a price.")]
    [Range(0.01, 1000000, ErrorMessage = "The price must be between $0.01 and $1,000,000.")]
    [RegularExpression(@"^-?\d+(\.\d{1,2})?$", ErrorMessage = "The price can have at most 2 decimal digits.")]
    public decimal? Price { get; set; }

    [Required(ErrorMessage = "Enter at least one specification.")]
    [StringLength(4000, ErrorMessage = "The specifications can have at most 4000 characters.")]
    public string Specifications { get; set; } = string.Empty;

    // Required only for a new product; when editing, empty means "keep the current image".
    public IFormFile? Image { get; set; }

    // Only for display.
    public string? CurrentImagePath { get; set; }

    // The specifications table and the AI assistant need "Key: Value" lines.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var lines = Specifications.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var line in lines)
        {
            var parts = line.Split(':', 2, StringSplitOptions.TrimEntries);
            if (parts.Length < 2 || parts[0] == string.Empty || parts[1] == string.Empty)
            {
                yield return new ValidationResult($"The line \"{line}\" must look like \"Key: Value\", for example \"RAM: 16 GB\".",
                    new[] { nameof(Specifications) });
                yield break; // one message is enough
            }
        }
    }
}
