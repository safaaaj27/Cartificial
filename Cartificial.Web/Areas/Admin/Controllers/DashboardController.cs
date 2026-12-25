using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Areas.Admin.Controllers;

public class DashboardController : AdminController
{
    // GET: /Admin
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }
}
