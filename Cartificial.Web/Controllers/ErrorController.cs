using Cartificial.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using static Cartificial.Web.Services.Texts;

namespace Cartificial.Web.Controllers;

// Program.cs sends every error here. The original request can be GET or POST,
// so there is no [HttpGet], and a failed form must not be checked for a token again.
[IgnoreAntiforgeryToken]
public class ErrorController : Controller
{
    [Route("Error/{code:int:range(400,599)}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Index(int code)
    {
        var (title, message) = code switch
        {
            400 => ("The form could not be sent", "The page may have been open for too long. Go back, refresh it and try again."),
            403 => ("Access denied", "Your account does not have permission to open this page."),
            404 => ("Page not found", "This page does not exist or is no longer available."),
            413 => ("The file is too large", "Go back and choose an image of at most 2 MB."),
            >= 500 => ("Something went wrong", "The problem is on our side. Please try again in a moment."),
            _ => ("The request could not be completed", "Go back to the home page and try again.")
        };

        title = T(title);
        message = T(message);

        Response.StatusCode = code; // a friendly page, but still the correct status code
        if (Request.HasJsonContentType())
        {
            return Json(new { message }); // the chat expects JSON, not a page
        }
        return View(new ErrorViewModel { StatusCode = code, Title = title, Message = message });
    }
}
