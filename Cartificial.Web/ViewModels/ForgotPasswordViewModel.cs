using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.ViewModels;

public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Enter your email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address, for example name@example.com.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;
}
