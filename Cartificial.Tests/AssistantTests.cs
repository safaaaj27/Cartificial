using System.Globalization;
using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.Services;
using Cartificial.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Tests;

// Checks what the server does with the AI's reply. The AI is fake, so no internet and no key are needed.
[Collection("Database")]
public class AssistantTests
{
    private readonly TestDatabase _database;

    public AssistantTests(TestDatabase database)
    {
        _database = database;
    }

    private class FakeAi : IAiClient
    {
        public string Reply { get; set; } = string.Empty;
        public string LastInput { get; private set; } = string.Empty;
        public Func<Task>? WhileThinking { get; set; }

        public async Task<string> AskAsync(string instructions, string input)
        {
            LastInput = input;
            if (WhileThinking != null)
            {
                await WhileThinking();
            }
            return Reply;
        }
    }

    private static string Reply(string type, string message, params int[] ids)
    {
        return $$"""{ "type": "{{type}}", "productIds": [{{string.Join(",", ids)}}], "message": "{{message}}" }""";
    }

    private async Task<AssistantAnswerViewModel> AskAsync(string question, string reply)
    {
        return await AskAsync(question, new FakeAi { Reply = reply });
    }

    private async Task<AssistantAnswerViewModel> AskAsync(string question, FakeAi ai)
    {
        await using var db = _database.NewContext();
        return await _database.NewAssistant(db, ai).AskAsync(question);
    }

    private async Task ChangeAsync(Product product, Action<Product> change)
    {
        await using var db = _database.NewContext();
        change(await db.Products.SingleAsync(p => p.Id == product.Id));
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task ValidRecommendation_ShowsDatabaseValues()
    {
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);

        var answer = await AskAsync("A lamp under $50", Reply("recommend", "A good lamp.", lamp.Id));

        var product = Assert.Single(answer.Products);
        Assert.Equal("recommend", answer.Type);
        Assert.Equal("A good lamp.", answer.Message);
        Assert.Equal(lamp.Name, product.Name);
        Assert.Equal(5, product.Stock);
        Assert.Contains("40.00", product.Price);
        Assert.Equal("White", product.Specifications.Single(s => s.Key == "Color").Value);
    }

    [Fact]
    public async Task InvalidAndDuplicateIds_AreDropped()
    {
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);

        var answer = await AskAsync("A lamp", Reply("recommend", "Two lamps.", 999999, lamp.Id, lamp.Id, -1));

        Assert.Equal(lamp.Id, Assert.Single(answer.Products).Id);
        Assert.DoesNotContain("Two lamps", answer.Message); // the text may describe a dropped product
    }

    [Fact]
    public async Task OnlyInvalidIds_SaysNothingFound()
    {
        var answer = await AskAsync("A lamp", Reply("recommend", "Buy this!", 999999));

        Assert.Equal("none", answer.Type);
        Assert.Equal("Oops, no suitable products were found this time!", answer.Message);
        Assert.Empty(answer.Products);
    }

    [Theory]
    [InlineData("recommend")]
    [InlineData("answer")]
    public async Task HiddenAndRemovedProducts_AreNeverSentOrShown(string type)
    {
        var hidden = await _database.AddProductAsync(price: 40, stock: 5);
        var removed = await _database.AddProductAsync(price: 40, stock: 5);
        await ChangeAsync(hidden, p => p.IsHidden = true);
        await ChangeAsync(removed, p => p.IsDeleted = true);
        var ai = new FakeAi { Reply = Reply(type, "Here.", hidden.Id, removed.Id) };

        var answer = await AskAsync("A lamp", ai);

        Assert.Empty(answer.Products);
        Assert.DoesNotContain(hidden.Name, ai.LastInput);
        Assert.DoesNotContain(removed.Name, ai.LastInput);
    }

    [Fact]
    public async Task ProductHiddenWhileTheAiIsThinking_IsNotShown()
    {
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);
        var ai = new FakeAi
        {
            Reply = Reply("recommend", "Here.", lamp.Id),
            WhileThinking = () => ChangeAsync(lamp, p => p.IsHidden = true)
        };

        Assert.Empty((await AskAsync("A lamp", ai)).Products);
    }

    [Fact]
    public async Task OutOfStock_IsNotRecommended_ButCanBeAnswered()
    {
        var lamp = await _database.AddProductAsync(price: 40, stock: 0);

        var recommendation = await AskAsync("A lamp", Reply("recommend", "Here.", lamp.Id));
        var direct = await AskAsync("Is the lamp in stock?", Reply("answer", "See below.", lamp.Id));

        Assert.Empty(recommendation.Products);
        Assert.Equal(0, Assert.Single(direct.Products).Stock);
    }

    [Fact]
    public async Task OverBudget_IsNotRecommended_AndDiscountCounts()
    {
        var expensive = await _database.AddProductAsync(price: 120, stock: 5);
        var onSale = await _database.AddProductAsync(price: 120, stock: 5);
        await using (var db = _database.NewContext())
        {
            db.Discounts.Add(new Discount
            {
                ProductId = onSale.Id,
                DiscountedPrice = 90,
                StartsAtUtc = DateTime.UtcNow.AddHours(-1),
                EndsAtUtc = DateTime.UtcNow.AddDays(1)
            });
            await db.SaveChangesAsync();
        }

        var answer = await AskAsync("A lamp under $100", Reply("recommend", "Here.", expensive.Id, onSale.Id));

        Assert.Equal(onSale.Id, Assert.Single(answer.Products).Id);
    }

    [Fact]
    public async Task MoreThanThree_ShowsOnlyThree()
    {
        var ids = new List<int>();
        for (var i = 0; i < 5; i++)
        {
            ids.Add((await _database.AddProductAsync(price: 40, stock: 5)).Id);
        }

        var answer = await AskAsync("Lamps", Reply("recommend", "Here.", ids.ToArray()));

        Assert.Equal(ids.Take(3), answer.Products.Select(p => p.Id));
    }

    // Every kind of product in the question must reach the AI, also with other words or a plural.
    [Theory]
    [InlineData("I need a smartwatch and headphones for running", "Smartwatches", "Headphones & Audio")]
    [InlineData("a watch and a tablet", "Smartwatches", "Tablets & E-readers")]
    [InlineData("earbuds and a camera", "Headphones & Audio", "Cameras")]
    [InlineData("a notebook, a mouse and a game console", "Laptops", "Accessories", "Gaming")]
    [InlineData("an accessory for my phone", "Accessories", "Smartphones")]
    public async Task EveryMentionedCategory_IsSent(string question, params string[] categories)
    {
        var ai = new FakeAi { Reply = Reply("none", "") };
        await using (var db = _database.NewContext())
        {
            foreach (var name in SeedProducts.CreateCategories().Select(c => c.Name))
            {
                if (!await db.Categories.AnyAsync(c => c.Name == name))
                {
                    db.Products.Add(new Product
                    {
                        Name = $"Item {Guid.NewGuid():N}", Description = "x", ImagePath = "/x.jpg",
                        Specifications = "Color: White", Price = 30, Stock = 5, Category = new Category { Name = name }
                    });
                }
            }
            await db.SaveChangesAsync();
        }

        await AskAsync(question, ai);

        using var input = System.Text.Json.JsonDocument.Parse(ai.LastInput);
        var sent = input.RootElement.GetProperty("products").EnumerateArray()
            .Select(p => p.GetProperty("category").GetString()).Distinct().Order();
        Assert.Equal(categories.Order(), sent);
    }

    [Fact]
    public async Task IdThatWasNotSent_IsDropped()
    {
        var expensive = await _database.AddProductAsync(price: 5000, stock: 5);
        await _database.AddProductAsync(price: 40, stock: 5);
        var ai = new FakeAi { Reply = Reply("answer", "Here.", expensive.Id) };

        // "gift" matches no product name, so only products within the budget are sent.
        var answer = await AskAsync("A gift under $50", ai);

        Assert.DoesNotContain(expensive.Name, ai.LastInput);
        Assert.Empty(answer.Products);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Sorry, I cannot do that.")]
    [InlineData("{ \"type\": \"recommend\", \"productIds\": [1")]
    [InlineData("{ \"type\": \"recommend\", \"productIds\": [\"one\"], \"message\": \"x\" }")]
    [InlineData("{ \"type\": \"delete\", \"productIds\": [], \"message\": \"x\" }")]
    [InlineData("null")]
    [InlineData("[]")]
    public async Task BrokenReply_GivesAReadableError(string reply)
    {
        var error = await Assert.ThrowsAsync<AiException>(() => AskAsync("A lamp", reply));

        Assert.Contains("ask me again", error.Message);
    }

    [Fact]
    public async Task Comparison_NeedsExactlyTwoProducts()
    {
        var first = await _database.AddProductAsync(price: 40, stock: 5);
        var second = await _database.AddProductAsync(price: 60, stock: 0);
        var third = await _database.AddProductAsync(price: 80, stock: 5);

        var two = await AskAsync("Compare lamps", Reply("compare", "The second is larger.", first.Id, second.Id));
        var one = await AskAsync("Compare lamps", Reply("compare", "x", first.Id, 999999));
        var three = await AskAsync("Compare lamps", Reply("compare", "x", first.Id, second.Id, third.Id));

        Assert.Equal("compare", two.Type);
        Assert.Equal(2, two.Products.Count);
        Assert.Equal("none", one.Type);
        Assert.Equal("none", three.Type);
    }

    [Fact]
    public async Task PriceWrittenByTheAi_IsRemoved()
    {
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);

        var answer = await AskAsync("Lamp price?", Reply("answer", "It is bright. It costs $12.50 today! Enjoy.", lamp.Id));

        Assert.Equal("It is bright. Enjoy.", answer.Message);
        Assert.Contains("40.00", answer.Products[0].Price);
    }

    [Theory]
    [InlineData("Both have a 512 GB SSD.")]
    [InlineData("It lasts 30 hours.")]
    [InlineData("It has a 13.6-inch screen.")]
    [InlineData("It weighs 1.24kg.")]
    [InlineData("There are 14 in stock.")]
    public async Task SpecificationValueWrittenByTheAi_IsRemoved(string sentence)
    {
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);

        var answer = await AskAsync("Tell me about the lamp", Reply("answer", "The iPhone 15 fits. " + sentence, lamp.Id));

        Assert.Equal("The iPhone 15 fits.", answer.Message);
    }

    [Theory]
    [InlineData("Laptop under $800 with 16 GB RAM", 799.99, 800)]
    [InlineData("laptop below 800 dollars", 799, 800)]
    [InlineData("up to $1,200", 1200, 1200.01)]
    [InlineData("max 500", 500, 501)]
    [InlineData("my budget is $300", 300, 301)]
    [InlineData("$250 or less", 250, 251)]
    [InlineData("under $1.5k", 1499, 1500)]
    [InlineData("over $900", 900, 899)]
    [InlineData("between $300 and $600", 300, 299)]
    [InlineData("between 300 and 600", 600, 601)]
    public void PriceLimit_IsUnderstood(string question, decimal allowed, decimal refused)
    {
        var limit = PriceLimit.Find(question);

        Assert.True(limit.Allows(allowed));
        Assert.False(limit.Allows(refused));
    }

    [Theory]
    [InlineData("A laptop under 2 kg")]
    [InlineData("a laptop below 800kg")]
    [InlineData("at least 16 GB RAM")]
    [InlineData("Less than 15 inches")]
    [InlineData("more than 20 hours of battery")]
    [InlineData("Compare iPhone 15 and Galaxy S24")]
    public void OtherNumbers_AreNotAPriceLimit(string question)
    {
        var limit = PriceLimit.Find(question);

        Assert.Null(limit.Min);
        Assert.Null(limit.Max);
    }

    // The numbers are in the currency of the question.
    [Theory]
    [InlineData("מחשב נייד עד 3000 שקל", 3000, 3001)]
    [InlineData("מחשב מתחת ל-800$", 799, 800)]
    [InlineData("אוזניות פחות מ-500 ש\"ח", 499, 500)]
    [InlineData("טלפון בין 1000 ל-2000 שקל", 1000, 999)]
    [InlineData("עד 3 אלף שקל", 3000, 3001)]
    [InlineData("לא יותר מ-500 שקל", 500, 501)]
    [InlineData("שעון מעל 700 ₪", 700, 699)]
    [InlineData("لابتوب أقل من 3000 شيكل", 2999, 3000)]
    [InlineData("هاتف حتى 800 دولار", 800, 801)]
    [InlineData("سماعات تحت ٥٠٠ شيكل", 499, 500)]
    [InlineData("بين 300 و 600 دولار", 600, 601)]
    [InlineData("under 3000 shekels", 2999, 3000)]
    public void PriceLimit_IsUnderstood_InHebrewAndArabic(string question, decimal allowed, decimal refused)
    {
        PriceLimit_IsUnderstood(question, allowed, refused);
    }

    [Theory]
    [InlineData("מחשב עד 2 קילו")]
    [InlineData("לפחות 16 GB RAM")]
    [InlineData("سماعات أكثر من 20 ساعة")]
    [InlineData("لابتوب أقل من 2 كيلو")]
    public void OtherNumbers_AreNotAPriceLimit_InHebrewAndArabic(string question)
    {
        OtherNumbers_AreNotAPriceLimit(question);
    }

    [Theory]
    [InlineData("אני מחפש מחשב נייד ואוזניות", "Laptops", "Headphones & Audio")]
    [InlineData("שעונים חכמים", "Smartwatches")]
    [InlineData("مصور يحتاج كاميرا ولابتوب", "Cameras", "Laptops")]
    [InlineData("أريد هاتف", "Smartphones")]
    public Task EveryMentionedCategory_IsSent_InHebrewAndArabic(string question, params string[] categories)
    {
        return EveryMentionedCategory_IsSent(question, categories);
    }

    // $1000 is 3310 shekels at 3.31.
    [Theory]
    [InlineData("A lamp under 3000 shekels", CurrencyService.Dollar, false)]
    [InlineData("A lamp under 3400 shekels", CurrencyService.Dollar, true)]
    [InlineData("A lamp under 3000", CurrencyService.Dollar, true)]
    [InlineData("A lamp under 3000", CurrencyService.Shekel, false)] // the visitor chose shekels
    [InlineData("A lamp under $3000", CurrencyService.Shekel, true)]
    public async Task Budget_UsesTheCurrencyOfTheQuestion(string question, string visitorCurrency, bool isFound)
    {
        var lamp = await _database.AddProductAsync(price: 1000, stock: 5);
        await using var db = _database.NewContext();
        var assistant = _database.NewAssistant(db, new FakeAi { Reply = Reply("recommend", "Here.", lamp.Id) }, currency: visitorCurrency);

        Assert.Equal(isFound ? 1 : 0, (await assistant.AskAsync(question)).Products.Count);
    }

    [Theory]
    [InlineData("זה מחשב קל. הוא עולה 3000 שקל.", "זה מחשב קל.")]
    [InlineData("הסוללה טובה. היא מחזיקה 20 שעות!", "הסוללה טובה.")]
    [InlineData("هذا خفيف. سعره 900 دولار.", "هذا خفيف.")]
    public async Task FiguresWrittenByTheAi_AreRemoved_InHebrewAndArabic(string message, string expected)
    {
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);

        Assert.Equal(expected, (await AskAsync("Lamp", Reply("answer", message, lamp.Id))).Message);
    }

    [Fact]
    public async Task Conversation_IsSaved_AndSentWithTheNextQuestion()
    {
        var lamp = await _database.AddProductAsync(price: 5000, stock: 5);
        var user = TestDatabase.NewVisitor(await _database.AddCustomerAsync());
        var ai = new FakeAi { Reply = Reply("answer", "A bright lamp.", lamp.Id) };
        await using var db = _database.NewContext();
        var assistant = _database.NewAssistant(db, ai, user);

        var id = (await assistant.AskAsync("Tell me about " + lamp.Name)).ConversationId;
        await assistant.AskAsync("A gift under $50", id); // the lamp does not fit, but it was shown a moment ago

        using var input = System.Text.Json.JsonDocument.Parse(ai.LastInput);
        var previous = Assert.Single(input.RootElement.GetProperty("previousMessages").EnumerateArray());
        Assert.Equal("A bright lamp.", previous.GetProperty("answer").GetString());
        Assert.Contains(lamp.Name, ai.LastInput);

        await ChangeAsync(lamp, p => p.Price = 4000);
        var history = (await assistant.GetConversationAsync(id)).Messages;
        Assert.Equal(new[] { "Tell me about " + lamp.Name, "A gift under $50" }, history.Select(m => m.Question));
        Assert.Contains("4,000.00", history[0].Answer.Products.Single().Price); // today's price

        await ChangeAsync(lamp, p => p.IsHidden = true);
        Assert.Empty((await assistant.GetConversationAsync(id)).Messages[0].Answer.Products);
    }

    [Fact]
    public async Task Conversation_BelongsToOneVisitor()
    {
        var first = TestDatabase.NewVisitor(await _database.AddCustomerAsync());
        var second = TestDatabase.NewVisitor(await _database.AddCustomerAsync());
        await using var db = _database.NewContext();
        var ai = new FakeAi { Reply = Reply("none", "Hello.") };
        var id = (await _database.NewAssistant(db, ai, first).AskAsync("My secret question")).ConversationId;

        // The second visitor knows the ID, and still finds, continues and deletes nothing.
        var stranger = _database.NewAssistant(db, ai, second);
        Assert.Empty((await stranger.GetConversationAsync(id)).Messages);
        Assert.Empty(await stranger.GetConversationsAsync());
        await stranger.AskAsync("What did we talk about?", id);
        Assert.DoesNotContain("My secret question", ai.LastInput);
        await stranger.DeleteConversationAsync(id);

        var owner = _database.NewAssistant(db, ai, first);
        Assert.Equal("My secret question", Assert.Single((await owner.GetConversationAsync(id)).Messages).Question);
        await owner.DeleteConversationAsync(id);
        Assert.Empty((await owner.GetConversationAsync(id)).Messages);
    }

    [Fact]
    public async Task NewChat_DoesNotMixWithTheOldOne_AndBothAreInTheList()
    {
        await using var db = _database.NewContext();
        var ai = new FakeAi { Reply = Reply("none", "Hello.") };
        var assistant = _database.NewAssistant(db, ai, TestDatabase.NewVisitor(await _database.AddCustomerAsync()));

        var first = (await assistant.AskAsync("First topic")).ConversationId;
        var second = (await assistant.AskAsync("Second topic")).ConversationId;
        Assert.DoesNotContain("First topic", ai.LastInput);

        await assistant.AskAsync("More about it", first);
        Assert.Contains("First topic", ai.LastInput);
        Assert.DoesNotContain("Second topic", ai.LastInput);

        // The last used conversation comes first.
        Assert.Equal(new[] { "First topic", "Second topic" }, (await assistant.GetConversationsAsync()).Select(c => c.Title));
        Assert.Equal(first, (await assistant.GetConversationAsync()).Id);
        Assert.Single((await assistant.GetConversationAsync(second)).Messages);

        await assistant.DeleteConversationAsync(first);
        Assert.Equal("Second topic", Assert.Single(await assistant.GetConversationsAsync()).Title);
    }

    [Theory]
    [InlineData("Show me laptops", "en")]
    [InlineData("מה המחיר של iPhone 15?", "he")]
    [InlineData("كم سعر iPhone 15؟", "ar")]
    [InlineData("iPhone 15", null)]
    [InlineData("128", null)]
    public void Language_IsFoundInTheQuestion(string question, string? expected)
    {
        Assert.Equal(expected, Texts.FindLanguage(question));
    }

    [Fact]
    public async Task Language_CanChangeInTheMiddleOfAConversation()
    {
        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("en"); // the page
            await using var db = _database.NewContext();
            var assistant = _database.NewAssistant(db, new FakeAi { Reply = Reply("answer", "OK") },
                TestDatabase.NewVisitor(await _database.AddCustomerAsync()));
            Guid? id = null;
            foreach (var (question, expected) in new[]
                { ("iPhone 15", "en"), ("שלום", "he"), ("iPhone 15", "he"), ("مرحبا", "ar"), ("And the cheapest?", "en") })
            {
                var language = await assistant.FindLanguageAsync(question, id);
                Assert.Equal(expected, language);
                Texts.UseLanguage(language);
                var answer = await assistant.AskAsync(question, id);
                Assert.Equal(expected, answer.Language);
                id = answer.ConversationId;
                CultureInfo.CurrentUICulture = new CultureInfo("en");
            }

            // Old answers keep their own language.
            var saved = (await assistant.GetConversationAsync(id)).Messages.Select(m => m.Answer).ToList();
            Assert.Equal(new[] { "en", "he", "he", "ar", "en" }, saved.Select(a => a.Language));
            Assert.Equal("מחיר", saved[1].Texts["price"]);
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    [Fact]
    public async Task CartProposal_UsesOurOwnText_AndAddsNothing()
    {
        var lamp = await _database.AddProductAsync(price: 40, stock: 5);
        var userId = await _database.AddCustomerAsync();
        await using var db = _database.NewContext();
        var assistant = _database.NewAssistant(db, new FakeAi { Reply = Reply("cart", "I added it for you!", lamp.Id) },
            TestDatabase.NewVisitor(userId));

        var answer = await assistant.AskAsync("Add the lamp to my cart");

        Assert.Equal("cart", answer.Type);
        Assert.Equal(lamp.Id, Assert.Single(answer.Products).Id);
        Assert.DoesNotContain("I added", answer.Message);
        Assert.Equal(0, await _database.CartItemCountAsync(userId));
        Assert.Equal("answer", (await assistant.GetConversationAsync()).Messages.Single().Answer.Type); // not asked again later
    }

    [Fact]
    public async Task CartProposal_ForAnUnavailableProduct_IsNotOffered()
    {
        var soldOut = await _database.AddProductAsync(price: 40, stock: 0);
        var hidden = await _database.AddProductAsync(price: 40, stock: 5);
        await ChangeAsync(hidden, p => p.IsHidden = true);

        var first = await AskAsync("Add the lamp", Reply("cart", "Sure!", soldOut.Id));
        var second = await AskAsync("Add the lamp", Reply("cart", "Sure!", hidden.Id));

        Assert.Equal("answer", first.Type);
        Assert.Contains("out of stock", first.Message);
        Assert.Equal("none", second.Type);
        Assert.Empty(second.Products);
    }

    [Fact]
    public async Task PastOrders_AreSentWithoutTheCustomersIdentity()
    {
        var bought = await _database.AddProductAsync(price: 40, stock: 5);
        var cancelled = await _database.AddProductAsync(price: 40, stock: 5);
        var hidden = await _database.AddProductAsync(price: 40, stock: 5);
        var userId = await _database.AddCustomerAsync();
        await using var db = _database.NewContext();
        foreach (var (product, status) in new[]
        {
            (bought, OrderStatus.Delivered), (cancelled, OrderStatus.Cancelled), (hidden, OrderStatus.Delivered)
        })
        {
            db.Orders.Add(new Order
            {
                UserId = userId, CheckoutId = Guid.NewGuid(), CreatedAtUtc = DateTime.UtcNow, Status = status, Total = 40,
                Items = { new OrderItem { ProductId = product.Id, Quantity = 1, ProductName = product.Name, OriginalUnitPrice = 40, PaidUnitPrice = 40 } }
            });
        }
        await db.SaveChangesAsync();
        await ChangeAsync(hidden, p => p.IsHidden = true);
        var email = (await db.Users.SingleAsync(u => u.Id == userId)).Email!;

        var ai = new FakeAi { Reply = Reply("none", "") };
        await _database.NewAssistant(db, ai, TestDatabase.NewVisitor(userId)).AskAsync("What do you suggest for me?");

        Assert.Equal(new[] { bought.Id }, PastOrderIds(ai));
        Assert.DoesNotContain(email, ai.LastInput);
        Assert.DoesNotContain("Tamar", ai.LastInput);
        Assert.DoesNotContain(userId, ai.LastInput);

        await AskAsync("What do you suggest for me?", ai); // a guest
        Assert.Empty(PastOrderIds(ai));
    }

    private static List<int> PastOrderIds(FakeAi ai)
    {
        using var input = System.Text.Json.JsonDocument.Parse(ai.LastInput);
        return input.RootElement.GetProperty("pastOrders").EnumerateArray().Select(p => p.GetProperty("id").GetInt32()).ToList();
    }
}
