using Cartificial.Web.Models;

namespace Cartificial.Web.ViewModels.Admin;

public class OrderRowViewModel
{
    public int Id { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int ItemCount { get; set; }
    public decimal Total { get; set; }
    public OrderStatus Status { get; set; }
}

public class CustomerRowViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int OrderCount { get; set; }
    public decimal TotalSpent { get; set; }
}

public class CustomerDetailsViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<OrderRowViewModel> Orders { get; set; } = new();
}
