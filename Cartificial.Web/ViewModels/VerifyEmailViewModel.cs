using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.ViewModels;

public class VerifyEmailViewModel
{
    [Required]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the code from the email.")]
    [RegularExpression("^[0-9]{4}$", ErrorMessage = "The code has exactly 4 digits.")]
    [Display(Name = "4-digit code")]
    public string Code { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
