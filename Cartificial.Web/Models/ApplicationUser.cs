using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Cartificial.Web.Models;

// IdentityUser already contains Id, Email and PasswordHash. We only add the name.
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    // The 4-digit code sent by email at registration. Only its hash is stored.
    [StringLength(200)]
    public string? EmailCodeHash { get; set; }
    public DateTime? EmailCodeSentAtUtc { get; set; }
    public int EmailCodeAttempts { get; set; }

    public List<Order> Orders { get; set; } = new();
}
