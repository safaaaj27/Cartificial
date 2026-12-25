using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
        return BackToCart(await _cart.AddAsync(productId), "The product was added to your cart.");
    }

    // POST: /Cart/Update
    [HttpPost]
    public async Task<IActionResult> Update(int productId, int quantity)
    {
        var error = ModelState.IsValid
            ? await _cart.SetQuantityAsync(productId, quantity)
            : "The quantity must be a whole number, at least 1.";
        return BackToCart(error, "The quantity was updated.");
    }

    // POST: /Cart/Remove
    [HttpPost]
    public async Task<IActionResult> Remove(int productId)
    {
        await _cart.RemoveAsync(productId);
        return BackToCart(null, "The product was removed from your cart.");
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
