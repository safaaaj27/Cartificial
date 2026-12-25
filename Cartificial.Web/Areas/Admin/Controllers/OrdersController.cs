using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Areas.Admin.Controllers;

public class OrdersController : AdminController
{
    private readonly OrderService _orders;

    public OrdersController(OrderService orders)
    {
        _orders = orders;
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
            TempData["Message"] = $"The order status is now {status}.";
        }
        else if (await _orders.GetForAdminAsync(id) == null)
        {
            return NotFound();
        }
        else
        {
            TempData["Error"] = "The customer cancelled this order, so its status cannot change.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}
