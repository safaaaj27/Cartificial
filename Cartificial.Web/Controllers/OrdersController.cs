using System.Security.Claims;
using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Cartificial.Web.Services.Texts;

namespace Cartificial.Web.Controllers;

[Authorize(Roles = Roles.Customer)]
public class OrdersController : Controller
{
    private readonly OrderService _orders;
    private readonly OrderEmailService _emails;

    public OrdersController(OrderService orders, OrderEmailService emails)
    {
        _orders = orders;
        _emails = emails;
    }

    // From the login cookie, never from the address or a form.
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // GET: /Orders
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await _orders.GetForCustomerAsync(CurrentUserId));
    }

    // GET: /Orders/Details/5
    // Someone else's order gives 404, exactly like an order that does not exist.
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var order = await _orders.FindForCustomerAsync(id, CurrentUserId);
        return order == null ? NotFound() : View(order);
    }

    // POST: /Orders/Cancel/5
    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        if (await _orders.FindForCustomerAsync(id, CurrentUserId) == null)
        {
            return NotFound();
        }

        if (await _orders.CancelAsync(id, CurrentUserId))
        {
            var emailSent = await _emails.SendCancellationAsync(id);
            TempData["Message"] = T("Your order is cancelled.") + " "
                + (emailSent ? T("We sent you an email about it.") : T("We could not send you an email about it."));
        }
        else
        {
            TempData["Error"] = T("This order cannot be cancelled. It was already sent or cancelled.");
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}
