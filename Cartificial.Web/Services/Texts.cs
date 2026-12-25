using System.Globalization;
using System.Resources;

namespace Cartificial.Web.Services;

// Translates the shop's own texts. The key is the English text itself, so the code stays readable.
// Hebrew is in Resources/Texts.he.resx and Arabic in Resources/Texts.ar.resx.
public static class Texts
{
    private static readonly ResourceManager Translations =
        new("Cartificial.Web.Resources.Texts", typeof(Texts).Assembly);

    public static bool IsRightToLeft => CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft;

    // Uses the language of the current request. A text without a translation stays in English.
    public static string T(string english)
    {
        return Translations.GetString(english) ?? english;
    }

    // For example T("Only {0} left in stock.", 3)
    public static string T(string english, params object?[] values)
    {
        return string.Format(T(english), values.Select(v => v is string text ? KeepTogether(text) : v).ToArray());
    }

    // Carti answers in the language of the question, also when the page is in another language.
    // English letters say nothing: "iPhone 15" can be part of any language, so then the page decides.
    public static void UseLanguageOf(string text)
    {
        if (text.Any(c => c is >= '\u05D0' and <= '\u05EA'))
        {
            CultureInfo.CurrentUICulture = new CultureInfo("he");
        }
        else if (text.Any(c => c is >= '\u0621' and <= '\u064A'))
        {
            CultureInfo.CurrentUICulture = new CultureInfo("ar");
        }
    }

    // Order dates are stored in UTC and shown in local time, with the month in the visitor's language.
    public static string ShowDate(DateTime utc)
    {
        var format = IsRightToLeft ? "d MMMM yyyy, HH:mm" : "MMMM d, yyyy, HH:mm";
        return utc.ToLocalTime().ToString(format, CultureInfo.CurrentUICulture);
    }

    // Two invisible characters around an English name or a price inside a Hebrew or Arabic sentence.
    // Without them, the browser may show "$" or ")" on the wrong side.
    public static string KeepTogether(string text)
    {
        return IsRightToLeft ? $"\u2068{text}\u2069" : text;
    }
}
