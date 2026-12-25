using Cartificial.Web.Services;
using Cartificial.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Controllers;

public class ProductsController : Controller
{
    private readonly CatalogService _catalog;

    public ProductsController(CatalogService catalog)
    {
        _catalog = catalog;
    }

    // GET: /Products?Search=laptop&MaxPrice=800
    [HttpGet]
    public async Task<IActionResult> Index(CatalogFilterViewModel filter)
    {
        var model = new CatalogViewModel
        {
            Filter = filter,
            Categories = await _catalog.GetCategoriesAsync()
        };
        if (ModelState.IsValid)
        {
            model.Products = await _catalog.SearchAsync(filter);
        }
        return View(model);
    }

    // GET: /Products/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var product = await _catalog.GetDetailsAsync(id);
        return product == null ? NotFound() : View(product);
    }
}
