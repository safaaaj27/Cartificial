using Cartificial.Web.Models;

namespace Cartificial.Web.ViewModels;

// One order in a list, for the customer and for the administrator.
public class OrderRowViewModel
{
    public int Id { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int ItemCount { get; set; }
    public decimal Total { get; set; }
    public OrderStatus Status { get; set; }
}
