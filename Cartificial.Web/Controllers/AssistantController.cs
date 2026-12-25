using Cartificial.Web.Services;
using Cartificial.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using static Cartificial.Web.Services.Texts;

namespace Cartificial.Web.Controllers;

// The chat with Carti. Open to everyone, also guests.
public class AssistantController : Controller
{
    private readonly AiAssistantService _assistant;

    public AssistantController(AiAssistantService assistant)
    {
        _assistant = assistant;
    }

    // GET: /Assistant
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    // POST: /Assistant/Ask
    // JSON in, JSON out. Status codes: 200, 400 (invalid question), 503 (AI unavailable), 504 (AI too slow).
    [HttpPost]
    public async Task<IActionResult> Ask([FromBody] AskViewModel? model)
    {
        if (model == null)
        {
            return BadRequest(new { message = T("The question could not be read. Please try again.") });
        }
        if (!ModelState.IsValid)
        {
            var error = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            return BadRequest(new { message = error });
        }

        try
        {
            return Json(await _assistant.AskAsync(model.Question.Trim()));
        }
        catch (AiException ex)
        {
            var status = ex.IsTimeout ? StatusCodes.Status504GatewayTimeout : StatusCodes.Status503ServiceUnavailable;
            return StatusCode(status, new { message = T(ex.Message) });
        }
    }
}
