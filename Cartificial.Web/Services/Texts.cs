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

    // Common words that show that a question is in English.
    private static readonly HashSet<string> EnglishWords = new()
    {
        "the", "is", "are", "it", "this", "that", "these", "and", "or", "for", "from", "with", "without", "under", "than",
        "what", "which", "who", "how", "much", "do", "does", "can", "could", "have", "has", "need", "want", "looking",
        "show", "find", "compare", "tell", "add", "buy", "give", "suggest", "recommend", "you", "my", "about", "between",
        "cheap", "cheaper", "cheapest", "better", "best", "good", "something", "gift",
        "hi", "hello", "hey", "thanks", "thank", "please", "yes"
    };

    // The language of a chat question: "he", "ar" or "en". Null if it is not clear:
    // "iPhone 15" can be part of any language.
    public static string? FindLanguage(string text)
    {
        var hebrew = text.Count(c => c is >= '\u05D0' and <= '\u05EA');
        var arabic = text.Count(c => c is >= '\u0621' and <= '\u064A');
        if (hebrew + arabic > 0)
        {
            return hebrew >= arabic ? "he" : "ar"; // also with an English product name in the sentence
        }
        var words = text.ToLowerInvariant().Split(' ', '.', ',', '!', '?', '\'', '\u2019');
        return words.Any(EnglishWords.Contains) ? "en" : null;
    }

    // From here on, T uses this language. It ends with the current request.
    public static void UseLanguage(string language)
    {
        CultureInfo.CurrentUICulture = new CultureInfo(language);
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
