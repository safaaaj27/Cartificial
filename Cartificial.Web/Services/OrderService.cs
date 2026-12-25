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
            .Include(o => o.Items)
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

    public async Task<bool> SetStatusAsync(int id, OrderStatus status)
    {
        return await _db.Orders.Where(o => o.Id == id)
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
                TotalSpent = u.Orders.Sum(o => o.Total)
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
                CustomerName = o.User.FullName,
                ItemCount = o.Items.Sum(i => i.Quantity),
                Total = o.Total,
                Status = o.Status
            });
    }
}
