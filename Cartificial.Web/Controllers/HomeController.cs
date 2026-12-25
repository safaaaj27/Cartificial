using Cartificial.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Controllers;

public class HomeController : Controller
{
    private readonly CatalogService _catalog;

    public HomeController(CatalogService catalog)
    {
        _catalog = catalog;
    }

    // GET: /
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await _catalog.GetHomePageAsync());
    }
}
