using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.Models;

// A cart belongs to a logged-in user (UserId) or to a guest (GuestId), never both.
public class Cart
{
    public int Id { get; set; }

    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    [StringLength(64)]
    public string? GuestId { get; set; }

    public List<CartItem> Items { get; set; } = new();
}
