using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using Cartificial.Web.Services;
using Cartificial.Web.ViewModels;

namespace Cartificial.Tests;

[Collection("Database")]
public class LanguageAndCurrencyTests
{
    private readonly TestDatabase _database;

    public LanguageAndCurrencyTests(TestDatabase database)
    {
        _database = database;
    }

    private static Dictionary<string, string> Load(string language)
    {
        var manager = new ResourceManager("Cartificial.Web.Resources.Texts", typeof(Texts).Assembly);
        return manager.GetResourceSet(new CultureInfo(language), createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);
    }

    [Fact]
    public void HebrewAndArabic_HaveTheSameTexts_WithTheSamePlaceholders()
    {
        var hebrew = Load("he");
        var arabic = Load("ar");

        Assert.NotEmpty(hebrew);
        Assert.Equal(hebrew.Keys.Order(), arabic.Keys.Order());
        foreach (var english in hebrew.Keys)
        {
            Assert.Equal(Placeholders(english), Placeholders(hebrew[english]));
            Assert.Equal(Placeholders(english), Placeholders(arabic[english]));
        }
    }

    private static List<string> Placeholders(string text)
    {
        return Regex.Matches(text, @"\{\d\}").Select(m => m.Value).Order().ToList();
    }

    [Fact]
    public void Text_UsesTheLanguageOfTheRequest_AndFallsBackToEnglish()
    {
        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("he");
            Assert.Equal("סל", Texts.T("Cart"));
            Assert.Equal("Not translated", Texts.T("Not translated"));
            CultureInfo.CurrentUICulture = new CultureInfo("en");
            Assert.Equal("Cart", Texts.T("Cart"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    [Theory]
    [InlineData("USD", "/", "$49.99")]
    [InlineData("ILS", "/", "₪165.47")]       // 49.99 * 3.31 = 165.4669
    [InlineData("ILS", "/Admin", "$49.99")]   // the admin area always shows dollars
    [InlineData("something", "/", "$49.99")]
    public void Price_IsShownInTheChosenCurrency(string currency, string path, string expected)
    {
        Assert.Equal(expected, TestDatabase.NewCurrency(currency, path).Show(49.99m));
    }

    [Fact]
    public async Task PriceFilter_UsesThePriceOnTheScreen()
    {
        var lamp = await _database.AddProductAsync(price: 49.99m, stock: 1); // ₪165.47
        await using var db = _database.NewContext();
        var catalog = new CatalogService(db, new PricingService());

        async Task<bool> IsFound(decimal min, decimal max) => (await catalog.SearchAsync(new CatalogFilterViewModel
        {
            CategoryId = lamp.CategoryId, MinPrice = min, MaxPrice = max, Rate = 3.31m
        })).Count == 1;

        Assert.True(await IsFound(165.47m, 165.47m));
        Assert.False(await IsFound(100, 165.46m));
        Assert.False(await IsFound(165.48m, 200));
    }
}
