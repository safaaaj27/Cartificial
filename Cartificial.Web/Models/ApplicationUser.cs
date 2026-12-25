using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Cartificial.Web.Models;

// IdentityUser already contains Id, Email and PasswordHash. We only add the name.
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    public List<Order> Orders { get; set; } = new();
}
