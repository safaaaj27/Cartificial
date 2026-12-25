using Cartificial.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Areas.Admin.Controllers;

public class DashboardController : AdminController
{
    private readonly DashboardService _dashboard;

    public DashboardController(DashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    // GET: /Admin
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await _dashboard.GetAsync());
    }
}
