using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.Models;

// An order row exists only after a successful simulated payment.
public class Order
{
    public int Id { get; set; }

    // Empty after the customer's account was deleted. The order itself stays.
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    // Unique in the database: the same checkout can never create two orders.
    public Guid CheckoutId { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public decimal Total { get; set; }

    // Snapshot: where this order goes. A later order can have another address.
    [StringLength(100)]
    public string ShippingName { get; set; } = string.Empty;
    [StringLength(30)]
    public string ShippingPhone { get; set; } = string.Empty;
    [StringLength(200)]
    public string ShippingStreet { get; set; } = string.Empty;
    [StringLength(100)]
    public string ShippingCity { get; set; } = string.Empty;
    [StringLength(10)]
    public string? ShippingPostalCode { get; set; }

    // The language of the customer at checkout: en, he or ar. Later emails use it.
    [StringLength(2)]
    public string Language { get; set; } = "en";

    // Too late once the parcel is on its way.
    public bool CanBeCancelled => Status == OrderStatus.Pending || Status == OrderStatus.Processing;

    public List<OrderItem> Items { get; set; } = new();
}
