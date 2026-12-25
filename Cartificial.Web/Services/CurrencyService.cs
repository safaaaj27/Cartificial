using System.Globalization;
using System.Text.RegularExpressions;

namespace Cartificial.Web.Services;

// Shows prices in the currency the visitor chose. The database, the checkout and the orders always use dollars,
// so this changes only what is on the screen.
public class CurrencyService
{
    public const string CookieName = "Cartificial.Currency";
    public const string Dollar = "USD";
    public const string Shekel = "ILS";

    private static readonly CultureInfo ShekelFormat = CreateShekelFormat();
    private readonly decimal _shekelsPerDollar;

    public CurrencyService(IHttpContextAccessor httpContextAccessor, IConfiguration configuration)
    {
        var request = httpContextAccessor.HttpContext?.Request;
        // The admin area always shows dollars, because the administrator types prices in dollars.
        IsShekel = request != null
            && request.Cookies[CookieName] == Shekel
            && !request.Path.StartsWithSegments("/Admin");

        // Two decimals, like the prices in the database.
        _shekelsPerDollar = Math.Round(configuration.GetValue<decimal>("Currency:ShekelsPerDollar"), 2);
        if (_shekelsPerDollar <= 0)
        {
            throw new InvalidOperationException("Setting 'Currency:ShekelsPerDollar' must be above 0.");
        }
    }

    public bool IsShekel { get; }
    public string Symbol => IsShekel ? "₪" : "$";
    public decimal Rate => IsShekel ? _shekelsPerDollar : 1;

    // The currency of the prices in a question to Carti: the one that is named, or else the visitor's choice.
    public bool IsShekelQuestion(string question)
    {
        if (Regex.IsMatch(question, @"₪|shekel|\b(nis|ils)\b|שקל|ש[""״]?ח(?!\p{L})|شيكل|شيقل|شواكل", RegexOptions.IgnoreCase))
        {
            return true;
        }
        return IsShekel && !Regex.IsMatch(question, @"\$|dollar|\busd\b|דולר|دولار", RegexOptions.IgnoreCase);
    }

    public decimal ToShekels(decimal dollars)
    {
        return Math.Round(dollars * _shekelsPerDollar, 2, MidpointRounding.AwayFromZero);
    }

    // 100 becomes "$100.00" or "₪331.00".
    public string Show(decimal dollars)
    {
        var amount = Math.Round(dollars * Rate, 2, MidpointRounding.AwayFromZero);
        return Texts.KeepTogether(IsShekel ? amount.ToString("C", ShekelFormat) : ShowDollars(amount));
    }

    // The amount that is really charged.
    public static string ShowDollars(decimal dollars)
    {
        return dollars.ToString("C", CultureInfo.GetCultureInfo("en-US"));
    }

    private static CultureInfo CreateShekelFormat()
    {
        var format = new CultureInfo("en-US");
        format.NumberFormat.CurrencySymbol = "₪";
        return format;
    }
}
