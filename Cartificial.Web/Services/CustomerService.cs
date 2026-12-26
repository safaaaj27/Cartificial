using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Services;

// Deletes a customer's account for the administrator.
public class CustomerService
{
    public const string DeletedName = "Deleted customer";

    private readonly ApplicationDbContext _db;

    public CustomerService(ApplicationDbContext db)
    {
        _db = db;
    }

    // Returns an error message, or null if the account is deleted. Everything happens completely or not at all.
    public async Task<string?> DeleteAsync(string userId)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var orders = _db.Orders.Where(o => o.UserId == userId);
        if (await orders.AnyAsync(o => o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled))
        {
            return "This customer has an order that is not delivered yet. Finish the order first.";
        }

        if (await orders.AnyAsync())
        {
            await RemovePersonalDataAsync(userId);
        }
        else
        {
            // The database also deletes the cart, chats, reviews and role of this user (cascade).
            await _db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync();
        }

        await transaction.CommitAsync();
        return null;
    }

    // Old orders must stay correct, so the user row stays too, but nothing in it says who it was.
    private async Task RemovePersonalDataAsync(string userId)
    {
        await _db.Carts.Where(c => c.UserId == userId).ExecuteDeleteAsync();
        await _db.ChatMessages.Where(m => m.UserId == userId).ExecuteDeleteAsync();
        await _db.Reviews.Where(r => r.UserId == userId).ExecuteDeleteAsync();
        await _db.UserRoles.Where(r => r.UserId == userId).ExecuteDeleteAsync(); // no longer in the list of customers

        await _db.Orders.Where(o => o.UserId == userId).ExecuteUpdateAsync(set => set
            .SetProperty(o => o.ShippingName, "")
            .SetProperty(o => o.ShippingPhone, "")
            .SetProperty(o => o.ShippingStreet, "")
            .SetProperty(o => o.ShippingCity, "")
            .SetProperty(o => o.ShippingPostalCode, (string?)null));

        // Without an email and a password nobody can log in. The email can be registered again.
        await _db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(set => set
            .SetProperty(u => u.FullName, DeletedName)
            .SetProperty(u => u.Email, (string?)null)
            .SetProperty(u => u.NormalizedEmail, (string?)null)
            .SetProperty(u => u.UserName, (string?)null)
            .SetProperty(u => u.NormalizedUserName, (string?)null)
            .SetProperty(u => u.PasswordHash, (string?)null)
            .SetProperty(u => u.SecurityStamp, Guid.NewGuid().ToString())); // ends a login that is still open
    }
}
