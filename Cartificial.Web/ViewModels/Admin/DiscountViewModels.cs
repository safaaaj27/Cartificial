using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.ViewModels.Admin;

public class DiscountCreateViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Choose a product.")]
    [Display(Name = "Product")]
    public int? ProductId { get; set; }

    [Required(ErrorMessage = "Enter the discounted price.")]
    [Range(0.01, 1000000, ErrorMessage = "The discounted price must be above 0.")]
    [RegularExpression(@"^-?\d+(\.\d{1,2})?$", ErrorMessage = "The price can have at most 2 decimal digits.")]
    [Display(Name = "Discounted price")]
    public decimal? DiscountedPrice { get; set; }

    // The admin works in local time. The database stores UTC.
    [Required(ErrorMessage = "Enter the start date and time.")]
    [Display(Name = "Starts at")]
    public DateTime? StartsAt { get; set; }

    [Required(ErrorMessage = "Enter the end date and time.")]
    [Display(Name = "Ends at")]
    public DateTime? EndsAt { get; set; }

    // Nullable, because ASP.NET reads them even when the form was sent without dates.
    public DateTime? StartsAtUtc => StartsAt?.ToUniversalTime();
    public DateTime? EndsAtUtc => EndsAt?.ToUniversalTime();

    // Called only when the attributes above are satisfied, so the dates are not null.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndsAtUtc <= StartsAtUtc)
        {
            yield return new ValidationResult("The discount must end after it starts.", new[] { nameof(EndsAt) });
        }
        else if (EndsAtUtc - StartsAtUtc > TimeSpan.FromDays(7))
        {
            yield return new ValidationResult("A discount can last at most 7 days.", new[] { nameof(EndsAt) });
        }
        else if (EndsAtUtc <= DateTime.UtcNow)
        {
            yield return new ValidationResult("The end date is already in the past.", new[] { nameof(EndsAt) });
        }

        if (StartsAtUtc > DateTime.UtcNow.AddYears(1))
        {
            yield return new ValidationResult("The discount must start within one year.", new[] { nameof(StartsAt) });
        }
    }
}

public class DiscountRowViewModel
{
    public int Id { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal OriginalPrice { get; set; }
    public decimal DiscountedPrice { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }

    public string Status
    {
        get
        {
            var now = DateTime.UtcNow;
            if (EndsAtUtc <= now)
            {
                return "Ended";
            }
            return StartsAtUtc > now ? "Planned" : "Active";
        }
    }
}
