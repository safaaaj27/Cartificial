using Cartificial.Web.Services;
using Cartificial.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Areas.Admin.Controllers;

public class DiscountsController : AdminController
{
    private readonly DiscountService _discounts;
    private readonly ProductAdminService _products;

    public DiscountsController(DiscountService discounts, ProductAdminService products)
    {
        _discounts = discounts;
        _products = products;
    }

    // GET: /Admin/Discounts
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await _discounts.GetListAsync());
    }

    // GET: /Admin/Discounts/Create
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        // Suggest a full week starting now.
        var now = DateTime.Now;
        ViewData["Products"] = await _products.GetListAsync();
        return View(new DiscountCreateViewModel { StartsAt = now, EndsAt = now.AddDays(7) });
    }

    // POST: /Admin/Discounts/Create
    [HttpPost]
    public async Task<IActionResult> Create(DiscountCreateViewModel model)
    {
        if (ModelState.IsValid)
        {
            var error = await _discounts.CreateAsync(model);
            if (error == null)
            {
                TempData["Message"] = "The discount was added.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, error);
        }

        ViewData["Products"] = await _products.GetListAsync();
        return View(model);
    }

    // POST: /Admin/Discounts/Delete/5
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _discounts.DeleteAsync(id))
        {
            return NotFound();
        }
        TempData["Message"] = "The discount was deleted. The original price applies now.";
        return RedirectToAction(nameof(Index));
    }
}
