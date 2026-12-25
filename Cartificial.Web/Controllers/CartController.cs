using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Cartificial.Web.Services.Texts;

namespace Cartificial.Web.Controllers;

// Guests and customers have a cart. An administrator gets 403.
[Authorize(Policy = Roles.ShopperPolicy)]
public class CartController : Controller
{
    private readonly CartService _cart;

    public CartController(CartService cart)
    {
        _cart = cart;
    }

    // GET: /Cart
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await _cart.GetCartAsync());
    }

    // POST: /Cart/Add
    [HttpPost]
    public async Task<IActionResult> Add(int productId)
    {
        return BackToCart(await _cart.AddAsync(productId), T("The product was added to your cart."));
    }

    // POST: /Cart/AddFromChat
    // The customer's click on a product in the chat. The same rules as above, but the answer is JSON,
    // in the language of the chat, which can be another one than the page.
    [HttpPost]
    public async Task<IActionResult> AddFromChat(int productId, string? language)
    {
        if (PreferencesController.Languages.Contains(language))
        {
            UseLanguage(language!);
        }
        var error = await _cart.AddAsync(productId);
        return error == null
            ? Json(new { message = T("The product was added to your cart.") })
            : BadRequest(new { message = error });
    }

    // POST: /Cart/Update
    [HttpPost]
    public async Task<IActionResult> Update(int productId, int quantity)
    {
        var error = ModelState.IsValid
            ? await _cart.SetQuantityAsync(productId, quantity)
            : T("The quantity must be a whole number, at least 1.");
        return BackToCart(error, T("The quantity was updated."));
    }

    // POST: /Cart/Remove
    [HttpPost]
    public async Task<IActionResult> Remove(int productId)
    {
        await _cart.RemoveAsync(productId);
        return BackToCart(null, T("The product was removed from your cart."));
    }

    private IActionResult BackToCart(string? error, string success)
    {
        if (error == null)
        {
            TempData["Message"] = success;
        }
        else
        {
            TempData["Error"] = error;
        }
        return RedirectToAction(nameof(Index));
    }
}
