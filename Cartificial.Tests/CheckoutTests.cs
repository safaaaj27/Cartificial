using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Cartificial.Web.Controllers;
using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Cartificial.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Tests;

[Collection("Database")]
public class CheckoutTests
{
    private const string GoodCard = "4242 4242 4242 4242";
    private const string DeclinedCard = "4000 0000 0000 0002";
    private readonly TestDatabase _database;

    public CheckoutTests(TestDatabase database)
    {
        _database = database;
    }

    private static CheckoutViewModel Form(decimal total, string card = GoodCard, Guid? checkoutId = null)
    {
        return new CheckoutViewModel
        {
            CheckoutId = checkoutId ?? Guid.NewGuid(),
            DisplayedTotal = total,
            CardNumber = card,
            ExpiryDate = "12/40",
            SecurityCode = "123",
            ShippingName = "Tamar Katz",
            ShippingPhone = "050-555-0199",
            ShippingStreet = "1 Test Street",
            ShippingCity = "Haifa"
        };
    }

    // One "Confirm Payment" click. Task.Run lets several clicks happen at the same time.
    private Task<CheckoutResult> ConfirmAsync(string userId, CheckoutViewModel form)
    {
        return Task.Run(async () =>
        {
            await using var db = _database.NewContext();
            var checkout = _database.NewCheckout(db, userId);
            // Like opening the checkout page first: the form remembers which products were shown.
            form.DisplayedItems ??= (await checkout.LoadAsync(form.BuyNowProductId, form.BuyNowQuantity))?.Summary;
            return await checkout.ConfirmAsync(form);
        });
    }

    [Fact]
    public async Task SuccessfulPayment_CreatesOrder_ReducesStock_EmptiesCart()
    {
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);
        var user = await _database.AddCustomerAsync(lamp);

        var result = await ConfirmAsync(user, Form(total: 40));

        Assert.Equal(CheckoutOutcome.OrderCreated, result.Outcome);
        Assert.Equal(4, await _database.StockOfAsync(lamp));
        Assert.Equal(1, await _database.OrderCountAsync(user));
        Assert.Equal(0, await _database.CartItemCountAsync(user));
    }

    [Fact]
    public async Task Address_IsSavedWithTheOrder_AndSuggestedOnlyToTheSameCustomer()
    {
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);
        var user = await _database.AddCustomerAsync(lamp);
        var other = await _database.AddCustomerAsync(lamp);
        var result = await ConfirmAsync(user, Form(total: 40));

        await using var db = _database.NewContext();
        var order = await db.Orders.SingleAsync(o => o.Id == result.OrderId);
        Assert.Equal("1 Test Street", order.ShippingStreet);
        Assert.Equal("Haifa", order.ShippingCity);

        var next = new CheckoutViewModel();
        await _database.NewCheckout(db, user).FillLastAddressAsync(next);
        Assert.Equal("1 Test Street", next.ShippingStreet);

        var stranger = new CheckoutViewModel();
        await _database.NewCheckout(db, other).FillLastAddressAsync(stranger);
        Assert.Equal("", stranger.ShippingStreet);
    }

    [Theory]
    [InlineData("050-123-4567", "Haifa", null, true)]
    [InlineData("+972 50 123 4567", "Haifa", "3303139", true)]
    [InlineData("call me", "Haifa", null, false)]
    [InlineData("123", "Haifa", null, false)]
    [InlineData("050-123-4567", "", null, false)]
    [InlineData("050-123-4567", "Haifa", "!!", false)]
    public void Address_IsValidated(string phone, string city, string? postalCode, bool isValid)
    {
        var form = Form(total: 40);
        form.ShippingPhone = phone;
        form.ShippingCity = city;
        form.ShippingPostalCode = postalCode;

        Assert.Equal(isValid, Validator.TryValidateObject(form, new ValidationContext(form), null, validateAllProperties: true));
    }

    // (a) Repeated 20 times, because a race may not show itself the first time.
    [Fact]
    public async Task TwoCustomers_LastUnit_OnlyOneSucceeds()
    {
        for (var round = 0; round < 20; round++)
        {
            var lamp = await _database.AddProductAsync(price: 40, stock: 1);
            var first = await _database.AddCustomerAsync(lamp);
            var second = await _database.AddCustomerAsync(lamp);

            var results = await Task.WhenAll(ConfirmAsync(first, Form(40)), ConfirmAsync(second, Form(40)));

            Assert.Single(results, r => r.Outcome == CheckoutOutcome.OrderCreated);
            Assert.Single(results, r => r.Outcome == CheckoutOutcome.CannotBuy);
            Assert.Equal(0, await _database.StockOfAsync(lamp));
            Assert.Equal(1, await _database.OrderCountAsync(first) + await _database.OrderCountAsync(second));
        }
    }

    // (b)
    [Fact]
    public async Task SameCheckoutTwiceAtOnce_CreatesOneOrder_ReducesStockOnce()
    {
        for (var round = 0; round < 20; round++)
        {
            var lamp = await _database.AddProductAsync(price: 40, stock: 5);
            var user = await _database.AddCustomerAsync(lamp);
            var checkoutId = Guid.NewGuid();

            var results = await Task.WhenAll(
                ConfirmAsync(user, Form(40, checkoutId: checkoutId)),
                ConfirmAsync(user, Form(40, checkoutId: checkoutId)));

            Assert.Single(results, r => r.Outcome == CheckoutOutcome.OrderCreated);
            Assert.Single(results, r => r.Outcome == CheckoutOutcome.AlreadyOrdered);
            Assert.Equal(results[0].OrderId, results[1].OrderId);
            Assert.Equal(1, await _database.OrderCountAsync(user));
            Assert.Equal(4, await _database.StockOfAsync(lamp));
        }
    }

    // (c)
    [Fact]
    public async Task DeclinedPayment_ChangesNothing_AndCanBeRetried()
    {
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);
        var user = await _database.AddCustomerAsync(lamp);
        var checkoutId = Guid.NewGuid();

        var declined = await ConfirmAsync(user, Form(40, DeclinedCard, checkoutId));

        Assert.Equal(CheckoutOutcome.PaymentFailed, declined.Outcome);
        Assert.Equal(0, await _database.OrderCountAsync(user));
        Assert.Equal(5, await _database.StockOfAsync(lamp));
        Assert.Equal(1, await _database.CartItemCountAsync(user));

        var retry = await ConfirmAsync(user, Form(40, GoodCard, checkoutId));
        Assert.Equal(CheckoutOutcome.OrderCreated, retry.Outcome);
    }

    // (d) Someone else buys the last lamp while this order, with two products, is being saved.
    [Fact]
    public async Task OneItemUnavailable_CancelsTheWholeOrder()
    {
        for (var round = 0; round < 20; round++)
        {
            var chair = await _database.AddProductAsync(price: 60, stock: 5);
            var lamp = await _database.AddProductAsync(price: 40, stock: 1);
            var both = await _database.AddCustomerAsync(chair, lamp);
            var lampOnly = await _database.AddCustomerAsync(lamp);

            var results = await Task.WhenAll(ConfirmAsync(both, Form(100)), ConfirmAsync(lampOnly, Form(40)));

            Assert.Single(results, r => r.Outcome == CheckoutOutcome.OrderCreated);
            Assert.Equal(0, await _database.StockOfAsync(lamp));
            var bothSucceeded = results[0].Outcome == CheckoutOutcome.OrderCreated;
            Assert.Equal(bothSucceeded ? 4 : 5, await _database.StockOfAsync(chair));
            Assert.Equal(bothSucceeded ? 1 : 0, await _database.OrderCountAsync(both));
            Assert.Equal(bothSucceeded ? 0 : 2, await _database.CartItemCountAsync(both));
        }
    }

    [Fact]
    public async Task HiddenProduct_CancelsTheWholeOrder()
    {
        var chair = await _database.AddProductAsync(price: 60, stock: 5);
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);
        var user = await _database.AddCustomerAsync(chair, lamp);
        await using (var db = _database.NewContext())
        {
            await db.Products.Where(p => p.Id == lamp.Id).ExecuteUpdateAsync(set => set.SetProperty(p => p.IsHidden, true));
        }

        var result = await ConfirmAsync(user, Form(100));

        Assert.Equal(CheckoutOutcome.CannotBuy, result.Outcome);
        Assert.Contains(lamp.Name, result.Message);
        Assert.Equal(0, await _database.OrderCountAsync(user));
        Assert.Equal(5, await _database.StockOfAsync(chair));
        Assert.Equal(2, await _database.CartItemCountAsync(user));
    }

    // (e)
    [Fact]
    public async Task Customer_CannotOpenAnotherCustomersOrder()
    {
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);
        var owner = await _database.AddCustomerAsync(lamp);
        var stranger = await _database.AddCustomerAsync();
        var orderId = (await ConfirmAsync(owner, Form(40))).OrderId;

        Assert.IsType<ViewResult>(await OpenOrderAsync(owner, orderId));
        Assert.IsType<NotFoundResult>(await OpenOrderAsync(stranger, orderId));
    }

    private async Task<IActionResult> OpenOrderAsync(string userId, int orderId)
    {
        await using var db = _database.NewContext();
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId) }, "Test");
        var controller = new OrdersController(new OrderService(db), emails: null!) // Details sends no email
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
        return await controller.Details(orderId);
    }

    [Fact]
    public async Task ChangedPrice_IsNotCharged_UntilTheCustomerConfirmsTheNewTotal()
    {
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);
        var user = await _database.AddCustomerAsync(lamp);

        var result = await ConfirmAsync(user, Form(total: 1)); // also covers a total changed in the browser

        Assert.Equal(CheckoutOutcome.TotalChanged, result.Outcome);
        Assert.Equal(0, await _database.OrderCountAsync(user));
        Assert.Equal(5, await _database.StockOfAsync(lamp));
    }

    // The cart was changed in another tab, and the new total is the same by chance.
    [Fact]
    public async Task ChangedCart_IsNotCharged_EvenIfTheTotalIsTheSame()
    {
        var chair = await _database.AddProductAsync(price: 40, stock: 5);
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);
        var user = await _database.AddCustomerAsync(lamp);
        var form = Form(total: 40);
        form.DisplayedItems = $"{chair.Id}x1"; // the page showed the chair

        var result = await ConfirmAsync(user, form);

        Assert.Equal(CheckoutOutcome.CartChanged, result.Outcome);
        Assert.Equal(0, await _database.OrderCountAsync(user));
        Assert.Equal(5, await _database.StockOfAsync(lamp));
        Assert.Equal(1, await _database.CartItemCountAsync(user));
    }

    [Fact]
    public async Task BuyNow_OrdersOnlyThatProduct_AndKeepsTheCart()
    {
        var chair = await _database.AddProductAsync(price: 60, stock: 5);
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);
        var user = await _database.AddCustomerAsync(chair);
        var form = Form(total: 80);
        form.BuyNowProductId = lamp.Id;
        form.BuyNowQuantity = 2;

        var result = await ConfirmAsync(user, form);

        Assert.Equal(CheckoutOutcome.OrderCreated, result.Outcome);
        Assert.Equal(3, await _database.StockOfAsync(lamp));
        Assert.Equal(5, await _database.StockOfAsync(chair));
        Assert.Equal(1, await _database.CartItemCountAsync(user));
    }

    // Many customers buy the same products at once. Nobody may get a database error (deadlock).
    [Fact]
    public async Task ManyCustomersAtOnce_StockIsExact()
    {
        var chair = await _database.AddProductAsync(price: 60, stock: 10);
        var lamp = await _database.AddProductAsync(price: 40, stock: 10);
        var users = new List<string>();
        for (var i = 0; i < 15; i++)
        {
            // Half of the carts have the products in the opposite order.
            users.Add(await (i % 2 == 0 ? _database.AddCustomerAsync(chair, lamp) : _database.AddCustomerAsync(lamp, chair)));
        }

        var results = await Task.WhenAll(users.Select(u => ConfirmAsync(u, Form(100))));

        Assert.Equal(10, results.Count(r => r.Outcome == CheckoutOutcome.OrderCreated));
        Assert.Equal(5, results.Count(r => r.Outcome == CheckoutOutcome.CannotBuy));
        Assert.Equal(0, await _database.StockOfAsync(chair));
        Assert.Equal(0, await _database.StockOfAsync(lamp));
    }
}
