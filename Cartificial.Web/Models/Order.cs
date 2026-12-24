using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.Models;

// An order row exists only after a successful simulated payment.
public class Order
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    // Unique in the database: the same checkout can never create two orders.
    public Guid CheckoutId { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public decimal Total { get; set; }

    public List<OrderItem> Items { get; set; } = new();
}
