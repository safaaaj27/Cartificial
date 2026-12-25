using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Cartificial.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cartificial.Web.Controllers;

// Only customers. A guest is sent to login first and then returns here.
[Authorize(Roles = Roles.Customer)]
public class CheckoutController : Controller
{
    private readonly CartService _cart;

    public CheckoutController(CartService cart)
    {
        _cart = cart;
    }

    // GET: /Checkout                          the whole cart
    // GET: /Checkout?productId=5&quantity=1   Buy Now: only this product
    [HttpGet]
    public async Task<IActionResult> Index(int? productId, int quantity = 1)
    {
        return productId == null ? await CheckoutCart() : await BuyNow(productId.Value, quantity);
    }

    private async Task<IActionResult> CheckoutCart()
    {
        var cart = await _cart.GetCartAsync();
        if (cart.Lines.Count == 0 || cart.HasProblems)
        {
            TempData["Error"] = cart.HasProblems
                ? "Some products cannot be bought right now. See the notes below."
                : "Your cart is empty. Add a product before checkout.";
            return RedirectToAction("Index", "Cart");
        }
        return View(new CheckoutViewModel { Cart = cart });
    }

    private async Task<IActionResult> BuyNow(int productId, int quantity)
    {
        var cart = await _cart.GetBuyNowAsync(productId, quantity);
        if (cart == null)
        {
            return NotFound();
        }

        var line = cart.Lines[0];
        if (!ModelState.IsValid || quantity < 1 || quantity > line.Stock)
        {
            TempData["Error"] = line.IsInStock
                ? $"Choose a quantity between 1 and {line.Stock}."
                : $"{line.Name} is out of stock.";
            return RedirectToAction("Details", "Products", new { id = productId });
        }
        return View(new CheckoutViewModel { Cart = cart, BuyNowProductId = productId });
    }
}
