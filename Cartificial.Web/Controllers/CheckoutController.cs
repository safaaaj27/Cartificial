using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Cartificial.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Cartificial.Web.Services.Texts;

namespace Cartificial.Web.Controllers;

// Only customers. A guest is sent to login first and then returns here.
[Authorize(Roles = Roles.Customer)]
public class CheckoutController : Controller
{
    private readonly CheckoutService _checkout;
    private readonly OrderEmailService _emails;

    public CheckoutController(CheckoutService checkout, OrderEmailService emails)
    {
        _checkout = checkout;
        _emails = emails;
    }

    // GET: /Checkout                          the whole cart
    // GET: /Checkout?productId=5&quantity=1   Buy Now: only this product
    [HttpGet]
    public async Task<IActionResult> Index(int? productId, int quantity = 1)
    {
        var cart = await _checkout.LoadAsync(productId, quantity);
        if (cart == null)
        {
            return NotFound();
        }

        if (productId != null)
        {
            var line = cart.Lines[0];
            if (!ModelState.IsValid || quantity < 1 || quantity > line.Stock)
            {
                TempData["Error"] = line.IsInStock
                    ? T("Choose a quantity between 1 and {0}.", line.Stock)
                    : T("{0} is out of stock.", line.Name);
                return RedirectToAction("Details", "Products", new { id = productId });
            }
        }
        else if (cart.Lines.Count == 0 || cart.HasProblems)
        {
            TempData["Error"] = cart.HasProblems
                ? T("Some products cannot be bought right now. See the notes below.")
                : T("Your cart is empty. Add a product before checkout.");
            return RedirectToAction("Index", "Cart");
        }

        var form = new CheckoutViewModel
        {
            Cart = cart,
            CheckoutId = Guid.NewGuid(),
            DisplayedTotal = cart.Total,
            DisplayedItems = cart.Summary,
            BuyNowProductId = productId,
            BuyNowQuantity = quantity
        };
        await _checkout.FillLastAddressAsync(form);
        return View(form);
    }

    // POST: /Checkout/Confirm
    [HttpPost]
    public async Task<IActionResult> Confirm(CheckoutViewModel form)
    {
        if (form.CheckoutId == Guid.Empty)
        {
            TempData["Error"] = T("The checkout page was not complete. Please start checkout again.");
            return RedirectToAction("Index", "Cart");
        }

        // The same checkout again (refresh, back button): show the order and change nothing.
        var existingOrderId = await _checkout.FindOrderIdAsync(form.CheckoutId);
        if (existingOrderId != null)
        {
            return ShowOrder(existingOrderId.Value, T("This order was already placed. You were not charged again."));
        }

        if (!ModelState.IsValid)
        {
            return await ShowAgain(form); // the messages are next to the fields
        }

        var result = await _checkout.ConfirmAsync(form);
        switch (result.Outcome)
        {
            case CheckoutOutcome.OrderCreated:
                // Only here, so a double click does not send a second email.
                var emailSent = await _emails.SendConfirmationAsync(result.OrderId);
                return ShowOrder(result.OrderId, T("Payment successful. Thank you for your order!") + " "
                    + (emailSent ? T("We sent you a confirmation email.") : T("We could not send the confirmation email, but your order is saved.")));

            case CheckoutOutcome.AlreadyOrdered:
                return ShowOrder(result.OrderId, T("This order was already placed. You were not charged again."));

            case CheckoutOutcome.CannotBuy:
                return CannotBuy(form, result.Message);

            default: // CartChanged, TotalChanged or PaymentFailed: stay on the page and allow another try
                ModelState.AddModelError(string.Empty, result.Message);
                return await ShowAgain(form);
        }
    }

    // A redirect after success, so refreshing the next page does not send the payment again.
    private IActionResult ShowOrder(int orderId, string message)
    {
        TempData["Message"] = message;
        return RedirectToAction("Details", "Orders", new { id = orderId });
    }

    private IActionResult CannotBuy(CheckoutViewModel form, string message)
    {
        TempData["Error"] = message;
        return RedirectToAction("Index", form.BuyNowProductId == null ? "Cart" : "Products");
    }

    private async Task<IActionResult> ShowAgain(CheckoutViewModel form)
    {
        var cart = await _checkout.LoadAsync(form.BuyNowProductId, form.BuyNowQuantity);
        if (cart == null || cart.Lines.Count == 0 || cart.HasProblems || cart.Lines.Any(l => l.Quantity < 1))
        {
            return CannotBuy(form, T("Some products cannot be bought right now. You were not charged."));
        }
        form.Cart = cart;

        // Show the new total and products, not the ones that were sent.
        ModelState.Remove(nameof(form.DisplayedTotal));
        form.DisplayedTotal = cart.Total;
        ModelState.Remove(nameof(form.DisplayedItems));
        form.DisplayedItems = cart.Summary;

        // Never send the card number back to the page. (A password field is always empty.)
        ModelState.SetModelValue(nameof(form.CardNumber), string.Empty, string.Empty);
        return View(nameof(Index), form);
    }
}
