using System.Security.Claims;
using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Controllers;

[Authorize(Roles = Roles.Customer)]
public class OrdersController : Controller
{
    private readonly OrderService _orders;

    public OrdersController(OrderService orders)
    {
        _orders = orders;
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
}
