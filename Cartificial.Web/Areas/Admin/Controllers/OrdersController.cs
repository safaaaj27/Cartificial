using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Areas.Admin.Controllers;

public class OrdersController : AdminController
{
    private readonly OrderService _orders;
    private readonly OrderEmailService _emails;

    public OrdersController(OrderService orders, OrderEmailService emails)
    {
        _orders = orders;
        _emails = emails;
    }

    // GET: /Admin/Orders?status=Pending
    [HttpGet]
    public async Task<IActionResult> Index(OrderStatus? status)
    {
        ViewData["Status"] = status;
        return View(await _orders.GetAllAsync(status));
    }

    // GET: /Admin/Orders/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var order = await _orders.GetForAdminAsync(id);
        return order == null ? NotFound() : View(order);
    }

    // POST: /Admin/Orders/SetStatus/5
    [HttpPost]
    public async Task<IActionResult> SetStatus(int id, OrderStatus? status)
    {
        // An unknown status cannot be converted to the enum, so ModelState is invalid.
        if (!ModelState.IsValid || status == null || status == OrderStatus.Cancelled)
        {
            TempData["Error"] = "Choose one of the four statuses.";
        }
        else if (await _orders.SetStatusAsync(id, status.Value))
        {
            var emailSent = await _emails.SendStatusAsync(id);
            TempData["Message"] = $"The order status is now {status}. "
                + (emailSent ? "The customer got an email about it." : "The email to the customer could not be sent.");
        }
        else
        {
            // Nothing changed. Find out why.
            var order = await _orders.GetForAdminAsync(id);
            if (order == null)
            {
                return NotFound();
            }
            TempData["Error"] = order.Status == OrderStatus.Cancelled
                ? "The customer cancelled this order, so its status cannot change."
                : $"The order status is already {status}. Nothing was changed.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}
