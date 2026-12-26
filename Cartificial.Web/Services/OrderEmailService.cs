using System.Text;
using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Microsoft.EntityFrameworkCore;
using static Cartificial.Web.Services.Texts;

namespace Cartificial.Web.Services;

// Writes the emails about an order. They are sent after the order is saved,
// so a problem with the email can never undo or block an order.
public class OrderEmailService
{
    private readonly ApplicationDbContext _db;
    private readonly EmailService _email;

    public OrderEmailService(ApplicationDbContext db, EmailService email)
    {
        _db = db;
        _email = email;
    }

    public Task<bool> SendConfirmationAsync(int orderId)
    {
        return SendAsync(orderId, "Cartificial order {0} is confirmed", "Thank you for your order! Here is what you bought:");
    }

    public Task<bool> SendCancellationAsync(int orderId)
    {
        return SendAsync(orderId, "Cartificial order {0} is cancelled", "Your order is cancelled, as you asked. These products will not be sent:");
    }

    // Sent when the administrator changes the status.
    public async Task<bool> SendStatusAsync(int orderId)
    {
        // The admin area is in English, but the customer gets the email in their own language.
        UseLanguage(await _db.Orders.Where(o => o.Id == orderId).Select(o => o.Language).FirstAsync());
        return await SendAsync(orderId, "News about your Cartificial order {0}", "The status of your order has changed. These are the products in it:");
    }

    // Returns false if the email could not be sent.
    private async Task<bool> SendAsync(int orderId, string subject, string introduction)
    {
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items)
            .FirstAsync(o => o.Id == orderId);
        if (order.User?.Email == null)
        {
            return false; // the account was deleted
        }

        var text = new StringBuilder();
        text.AppendLine(T("Hello {0},", order.User.FullName)).AppendLine();
        text.AppendLine(T(introduction)).AppendLine();
        text.AppendLine(T("Status") + ": " + T(order.Status.ToString())).AppendLine();
        foreach (var item in order.Items)
        {
            text.AppendLine($"{item.Quantity} x {item.ProductName}: {CurrencyService.ShowDollars(item.PaidUnitPrice * item.Quantity)}");
        }
        text.AppendLine().AppendLine(T("Total") + ": " + KeepTogether(CurrencyService.ShowDollars(order.Total))).AppendLine();
        if (order.Status != OrderStatus.Cancelled)
        {
            text.AppendLine(T("Shipping address") + ":");
            text.AppendLine(order.ShippingName);
            text.AppendLine(order.ShippingStreet);
            text.AppendLine($"{order.ShippingCity} {order.ShippingPostalCode}".Trim());
            text.AppendLine(T("Phone") + ": " + KeepTogether(order.ShippingPhone)).AppendLine();
        }
        text.AppendLine(T("Cartificial is a university project. The payment was simulated and no real money was used."));

        return await _email.SendAsync(order.User.Email, T(subject, $"#{order.Id}"), text.ToString());
    }
}
