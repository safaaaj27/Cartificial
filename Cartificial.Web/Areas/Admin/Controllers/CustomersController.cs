using Cartificial.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Areas.Admin.Controllers;

public class CustomersController : AdminController
{
    private readonly OrderService _orders;
    private readonly CustomerService _customers;

    public CustomersController(OrderService orders, CustomerService customers)
    {
        _orders = orders;
        _customers = customers;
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

    // POST: /Admin/Customers/Delete/{id}
    [HttpPost]
    public async Task<IActionResult> Delete(string id)
    {
        // Finds only users with the Customer role, so an administrator can never be deleted here.
        var customer = await _orders.GetCustomerAsync(id);
        if (customer == null)
        {
            return NotFound();
        }

        if (await _customers.DeleteAsync(id))
        {
            TempData["Message"] = $"The account of {customer.FullName} was deleted.";
        }
        else
        {
            TempData["Error"] = "This customer has an order that is not delivered yet. Finish the order first.";
        }
        return RedirectToAction(nameof(Index));
    }
}
