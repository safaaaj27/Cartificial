using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Services;

// Deletes a customer's account, for the administrator or for the customer.
public class CustomerService
{
    // Shown for an order without a customer.
    public const string DeletedName = "Deleted customer";

    private readonly ApplicationDbContext _db;

    public CustomerService(ApplicationDbContext db)
    {
        _db = db;
    }

    // Returns false if an order is not finished yet. Everything happens completely or not at all.
    public async Task<bool> DeleteAsync(string userId)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var orders = _db.Orders.Where(o => o.UserId == userId);
        if (await orders.AnyAsync(o => o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled))
        {
            return false;
        }

        // Finished orders stay, because sales and popularity need them, but not the address.
        await orders.ExecuteUpdateAsync(set => set
            .SetProperty(o => o.ShippingName, "")
            .SetProperty(o => o.ShippingPhone, "")
            .SetProperty(o => o.ShippingStreet, "")
            .SetProperty(o => o.ShippingCity, "")
            .SetProperty(o => o.ShippingPostalCode, (string?)null));

        // The database also deletes the cart, chats, reviews and role of this user (cascade),
        // and empties UserId in the orders (set null).
        await _db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync();

        await transaction.CommitAsync();
        return true;
    }
}
