using System.Text.Json;
using Cartificial.Web.Services;
using Cartificial.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Controllers;

public class HomeController : Controller
{
    private readonly CatalogService _catalog;
    private readonly IWebHostEnvironment _environment;

    public HomeController(CatalogService catalog, IWebHostEnvironment environment)
    {
        _catalog = catalog;
        _environment = environment;
    }

    // GET: /
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await _catalog.GetHomePageAsync());
    }

    // GET: /Home/Credits
    [HttpGet]
    public async Task<IActionResult> Credits()
    {
        var path = Path.Combine(_environment.ContentRootPath, "Data", "photo-credits.json");
        var json = await System.IO.File.ReadAllTextAsync(path);
        return View(JsonSerializer.Deserialize<List<PhotoCreditViewModel>>(json, JsonSerializerOptions.Web));
    }
}
