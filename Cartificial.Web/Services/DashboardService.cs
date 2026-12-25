using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Services;

// The numbers on the administrator's start page. It only reads.
public class DashboardService
{
    private const int LowStockLimit = 5;

    private readonly ApplicationDbContext _db;
    private readonly OrderService _orders;

    public DashboardService(ApplicationDbContext db, OrderService orders)
    {
        _db = db;
        _orders = orders;
    }

    public async Task<DashboardViewModel> GetAsync()
    {
        return new DashboardViewModel
        {
            TotalSales = await _db.Orders.Where(o => o.Status != OrderStatus.Cancelled).SumAsync(o => o.Total),
            OrderCount = await _db.Orders.CountAsync(),
            OpenOrderCount = await _db.Orders
                .CountAsync(o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.Processing),
            CustomerCount = (await _orders.GetCustomersAsync()).Count,
            LatestOrders = (await _orders.GetAllAsync(null)).Take(5).ToList(),
            LowStock = await _db.Products
                .Where(p => !p.IsDeleted && p.Stock <= LowStockLimit)
                .OrderBy(p => p.Stock).ThenBy(p => p.Name)
                .Select(p => new LowStockViewModel { Id = p.Id, Name = p.Name, ImagePath = p.ImagePath, Stock = p.Stock })
                .ToListAsync()
        };
    }
}
