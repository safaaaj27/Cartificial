using System.Net;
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
    private readonly IWebHostEnvironment _environment;

    public OrderEmailService(ApplicationDbContext db, EmailService email, IWebHostEnvironment environment)
    {
        _db = db;
        _email = email;
        _environment = environment;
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
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstAsync(o => o.Id == orderId);
        if (order.User?.Email == null)
        {
            return false; // the account was deleted
        }

        var start = new StringBuilder();
        start.AppendLine(T("Hello {0},", order.User.FullName)).AppendLine();
        start.AppendLine(T(introduction)).AppendLine();
        start.AppendLine(T("Status") + ": " + T(order.Status.ToString())).AppendLine();

        // The products are written twice: as plain text, and as table rows with pictures.
        var lines = new StringBuilder();
        var rows = new StringBuilder();
        var pictures = new List<EmailPicture>();
        foreach (var item in order.Items)
        {
            var line = KeepTogether($"{item.Quantity} x {item.ProductName}: {CurrencyService.ShowDollars(item.PaidUnitPrice * item.Quantity)}");
            lines.AppendLine(line);

            var image = "";
            var file = Path.Combine(_environment.WebRootPath, item.Product.ImagePath.TrimStart('/'));
            if (File.Exists(file))
            {
                var id = $"product{item.ProductId}";
                pictures.Add(new EmailPicture(id, file));
                image = $"<img src=\"cid:{id}\" width=\"120\" alt=\"\">";
            }
            rows.Append($"<tr><td style=\"padding:8px\">{image}</td><td style=\"padding:8px\">{ToHtml(line)}</td></tr>");
        }

        var end = new StringBuilder();
        end.AppendLine(T("Total") + ": " + KeepTogether(CurrencyService.ShowDollars(order.Total))).AppendLine();
        if (order.Status != OrderStatus.Cancelled)
        {
            end.AppendLine(T("Shipping address") + ":");
            end.AppendLine(order.ShippingName);
            end.AppendLine(KeepTogether(order.ShippingStreet));
            end.AppendLine($"{order.ShippingCity} {order.ShippingPostalCode}".Trim());
            end.AppendLine(T("Phone") + ": " + KeepTogether(order.ShippingPhone)).AppendLine();
        }
        end.AppendLine(T("Cartificial is a university project. The payment was simulated and no real money was used."));

        var text = $"{start}{lines}{Environment.NewLine}{end}";
        var direction = IsRightToLeft ? "rtl" : "ltr";
        var html = $"<div dir=\"{direction}\" style=\"font-family:Arial,sans-serif\">{ToHtml(start.ToString())}<table>{rows}</table><br>{ToHtml(end.ToString())}</div>";

        return await _email.SendAsync(order.User.Email, T(subject, $"#{order.Id}"), text, html, pictures);
    }

    // Names and addresses are typed by people, so they are encoded: "<b>" is shown as text and never runs as HTML.
    private static string ToHtml(string text)
    {
        return WebUtility.HtmlEncode(text).ReplaceLineEndings("<br>");
    }
}
