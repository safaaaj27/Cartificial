using Cartificial.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Areas.Admin.Controllers;

public class CustomersController : AdminController
{
    private readonly OrderService _orders;

    public CustomersController(OrderService orders)
    {
        _orders = orders;
    }

    // GET: /Admin/Customers
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await _orders.GetCustomersAsync());
    }

    // GET: /Admin/Customers/Details/{id}
    [HttpGet]
    public async Task<IActionResult> Details(string id)
    {
        var customer = await _orders.GetCustomerAsync(id);
        return customer == null ? NotFound() : View(customer);
    }
}
