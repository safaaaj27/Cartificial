using System.Diagnostics;
using Cartificial.Web.Models;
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

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
