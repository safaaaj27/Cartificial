namespace Cartificial.Web.ViewModels.Admin;

public class DashboardViewModel
{
    public decimal TotalSales { get; set; }
    public int OrderCount { get; set; }
    public int OpenOrderCount { get; set; } // Pending or Processing
    public int CustomerCount { get; set; }
    public List<OrderRowViewModel> LatestOrders { get; set; } = new();
    public List<LowStockViewModel> LowStock { get; set; } = new();
}

public class LowStockViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public int Stock { get; set; }
}
