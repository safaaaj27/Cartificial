using System.Security.Claims;
using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Cartificial.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Cartificial.Web.Services.Texts;

namespace Cartificial.Web.Controllers;

public class ProductsController : Controller
{
    private readonly CatalogService _catalog;
    private readonly CurrencyService _currency;
    private readonly ReviewService _reviews;

    public ProductsController(CatalogService catalog, CurrencyService currency, ReviewService reviews)
    {
        _catalog = catalog;
        _currency = currency;
        _reviews = reviews;
    }

    // From the login cookie, never from the address or a form. A guest has none.
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    // GET: /Products?Search=laptop&MaxPrice=800
    [HttpGet]
    public async Task<IActionResult> Index(CatalogFilterViewModel filter)
    {
        filter.Rate = _currency.Rate;
        var model = new CatalogViewModel
        {
            Filter = filter,
            Categories = await _catalog.GetCategoriesAsync()
        };
        if (ModelState.IsValid)
        {
            model.Products = await _catalog.SearchAsync(filter);
            if (model.Products.Count == 0)
            {
                // Perhaps a word is misspelled. Fix it and search once more.
                var corrected = await _catalog.CorrectSearchAsync(filter.Search);
                if (corrected != null)
                {
                    filter.Search = corrected; // the page shows this word: "Showing results for Laptop."
                    model.Products = await _catalog.SearchAsync(filter);
                }
            }
        }
        return View(model);
    }

    // GET: /Products/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var product = await _catalog.GetDetailsAsync(id);
        if (product == null)
        {
            return NotFound();
        }
        product.Reviews = await _reviews.GetAsync(id, CurrentUserId);
        return View(product);
    }

    // POST: /Products/Review/5
    // Everybody can read reviews. Only a customer who received the product can write one.
    [HttpPost]
    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> Review(int id, ReviewFormViewModel form)
    {
        var product = await _catalog.GetDetailsAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            // Show the page again, with the messages and what the customer wrote.
            product.Reviews = await _reviews.GetAsync(id, CurrentUserId);
            product.Reviews.Form = form;
            return View(nameof(Details), product);
        }

        if (await _reviews.SaveAsync(id, CurrentUserId!, form.Rating!.Value, form.Comment))
        {
            TempData["Message"] = T("Thank you! Your review is saved.");
        }
        else
        {
            TempData["Error"] = T("You can review a product only after your order with it was delivered.");
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Products/DeleteReview/5
    // Deletes the customer's own review of product 5.
    [HttpPost]
    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> DeleteReview(int id)
    {
        await _reviews.DeleteAsync(id, CurrentUserId!);
        TempData["Message"] = T("Your review was deleted.");
        return RedirectToAction(nameof(Details), new { id });
    }
}
