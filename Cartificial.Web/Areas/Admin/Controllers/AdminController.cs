using Cartificial.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Areas.Admin.Controllers;

// Every admin controller inherits from this class,
// so the permission check is written once and cannot be forgotten.
[Area("Admin")]
[Authorize(Roles = Roles.Administrator)]
public abstract class AdminController : Controller
{
    // For small forms that show one message at the top of the page.
    protected string FirstError()
    {
        return ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
    }
}
