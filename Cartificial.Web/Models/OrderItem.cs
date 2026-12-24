using System.ComponentModel.DataAnnotations;

namespace Cartificial.Web.Models;

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }

    // Snapshot: copied at purchase time, so later product changes
    // do not change old orders.
    [Required, StringLength(120)]
    public string ProductName { get; set; } = string.Empty;
    public decimal OriginalUnitPrice { get; set; }
    public decimal PaidUnitPrice { get; set; }
}
