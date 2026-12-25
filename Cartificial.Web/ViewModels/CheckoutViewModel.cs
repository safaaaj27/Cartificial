using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using static Cartificial.Web.Services.Texts;

namespace Cartificial.Web.ViewModels;

public class CheckoutViewModel : IValidatableObject
{
    // What is being bought. Always loaded from the database, never from the form.
    [BindNever, ValidateNever]
    public CartViewModel Cart { get; set; } = new();

    // Created when the checkout page opens. The same ID can never create two orders.
    public Guid CheckoutId { get; set; }

    // The total the customer saw. It is only compared with the real total, never charged.
    public decimal DisplayedTotal { get; set; }

    // The products and quantities the customer saw, also only compared.
    public string? DisplayedItems { get; set; }

    // Filled only for Buy Now. Empty means the whole cart.
    public int? BuyNowProductId { get; set; }
    public int BuyNowQuantity { get; set; } = 1;

    [Required(ErrorMessage = "Enter the card number.")]
    [RegularExpression(@"^([0-9]{4}[ \-]?){3}[0-9]{4}$", ErrorMessage = "The card number must have 16 digits.")]
    [Display(Name = "Card number")]
    public string CardNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the expiry date.")]
    [RegularExpression(@"^(0[1-9]|1[0-2])/[0-9]{2}$", ErrorMessage = "Write the expiry date as MM/YY, for example 08/30.")]
    [Display(Name = "Expiry date")]
    public string ExpiryDate { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the security code.")]
    [RegularExpression("^[0-9]{3}$", ErrorMessage = "The security code must have 3 digits.")]
    [DataType(DataType.Password)]
    [Display(Name = "Security code")]
    public string SecurityCode { get; set; } = string.Empty;

    // Runs only when the formats above are correct.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var month = int.Parse(ExpiryDate[..2]);
        var year = 2000 + int.Parse(ExpiryDate[3..]);
        var firstInvalidDay = new DateTime(year, month, 1).AddMonths(1); // a card is valid until the end of its month
        if (DateTime.Today >= firstInvalidDay)
        {
            yield return new ValidationResult(T("This card has expired."), new[] { nameof(ExpiryDate) });
        }
    }
}
