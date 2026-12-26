using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.ViewModels;
using Cartificial.Web.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Services;

// Reads orders for the customer and for the administrator.
public class OrderService
{
    private readonly ApplicationDbContext _db;

    public OrderService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<OrderRowViewModel>> GetForCustomerAsync(string userId)
    {
        return ToRows(_db.Orders.Where(o => o.UserId == userId)).ToListAsync();
    }

    // Always filtered by the user, so changing the number in the address shows nothing.
    public Task<Order?> FindForCustomerAsync(int id, string userId)
    {
        return _db.Orders.AsNoTracking()
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);
    }

    // status = null means all orders.
    public Task<List<OrderRowViewModel>> GetAllAsync(OrderStatus? status)
    {
        return ToRows(_db.Orders.Where(o => status == null || o.Status == status)).ToListAsync();
    }

    public Task<Order?> GetForAdminAsync(int id)
    {
        return _db.Orders.AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    // What this customer bought, newest first. Cancelled orders do not count.
    public Task<List<int>> GetBoughtProductIdsAsync(string userId, int count)
    {
        return _db.OrderItems
            .Where(i => i.Order.UserId == userId && i.Order.Status != OrderStatus.Cancelled)
            .GroupBy(i => i.ProductId)
            .OrderByDescending(g => g.Max(i => i.OrderId)).ThenBy(g => g.Key)
            .Select(g => g.Key)
            .Take(count)
            .ToListAsync();
    }

    // Cancels the customer's own order and puts the products back in stock, completely or not at all.
    // Returns false if it is not their order, or if it is too late.
    public async Task<bool> CancelAsync(int id, string userId)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        // One UPDATE checks and changes the status together. After a double click
        // the second one changes 0 rows, so the stock is given back only once.
        var rows = await _db.Orders
            .Where(o => o.Id == id && o.UserId == userId
                && (o.Status == OrderStatus.Pending || o.Status == OrderStatus.Processing))
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, OrderStatus.Cancelled));
        if (rows == 0)
        {
            return false;
        }

        // The same product order as in checkout, so the two cannot wait for each other forever.
        var items = await _db.OrderItems.AsNoTracking()
            .Where(i => i.OrderId == id).OrderBy(i => i.ProductId).ToListAsync();
        foreach (var item in items)
        {
            await _db.Products.Where(p => p.Id == item.ProductId)
                .ExecuteUpdateAsync(set => set.SetProperty(p => p.Stock, p => p.Stock + item.Quantity));
        }

        await transaction.CommitAsync();
        return true;
    }

    // For the administrator. A cancelled order stays cancelled, because its products are back in stock.
    // Returns true only if the status really changed, so a double click does not send two emails.
    public async Task<bool> SetStatusAsync(int id, OrderStatus status)
    {
        return await _db.Orders.Where(o => o.Id == id && o.Status != OrderStatus.Cancelled && o.Status != status)
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, status)) == 1;
    }

    public Task<List<CustomerRowViewModel>> GetCustomersAsync()
    {
        return Customers().OrderBy(u => u.FullName)
            .Select(u => new CustomerRowViewModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email!,
                OrderCount = u.Orders.Count,
                TotalSpent = u.Orders.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.Total)
            })
            .ToListAsync();
    }

    public async Task<CustomerDetailsViewModel?> GetCustomerAsync(string id)
    {
        var customer = await Customers().Where(u => u.Id == id)
            .Select(u => new CustomerDetailsViewModel { FullName = u.FullName, Email = u.Email! })
            .FirstOrDefaultAsync();
        if (customer != null)
        {
            customer.Orders = await ToRows(_db.Orders.Where(o => o.UserId == id)).ToListAsync();
        }
        return customer;
    }

    // Users who have the Customer role.
    private IQueryable<ApplicationUser> Customers()
    {
        return from user in _db.Users
               join userRole in _db.UserRoles on user.Id equals userRole.UserId
               join role in _db.Roles on userRole.RoleId equals role.Id
               where role.Name == Roles.Customer
               select user;
    }

    private static IQueryable<OrderRowViewModel> ToRows(IQueryable<Order> orders)
    {
        return orders.OrderByDescending(o => o.CreatedAtUtc)
            .Select(o => new OrderRowViewModel
            {
                Id = o.Id,
                CreatedAtUtc = o.CreatedAtUtc,
                CustomerName = o.User == null ? CustomerService.DeletedName : o.User.FullName,
                ItemCount = o.Items.Sum(i => i.Quantity),
                Total = o.Total,
                Status = o.Status
            });
    }
}
