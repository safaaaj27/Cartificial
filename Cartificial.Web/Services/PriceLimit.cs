using System.Globalization;
using System.Text.RegularExpressions;

namespace Cartificial.Web.Services;

// Finds a price limit in a question, for example "under $800" or "between $300 and $600".
// The server uses it to check the AI's recommendations. It understands English, Hebrew and Arabic.
// The currency is decided by CurrencyService.IsShekelQuestion.
public class PriceLimit
{
    // (?>...) reads the whole number at once, so "800" is never read as "80".
    private const string Number = @"[$₪]?\s*(?<{0}>(?>\d[\d,]*(?:\.\d+)?))(?<{0}k>k\b|\s*(?:אלף|אלפים|ألف|الف|آلاف|الاف)(?!\p{L}))?";

    // "under 2 kg" or "less than 10 hours" is not a price.
    private const string NotAUnit = @"(?!\s*(?:kg|g|grams?|gb|tb|mb|inch(?:es)?|""|hours?|hrs?|h|minutes?|days?|weeks?|months?"
        + @"|years?|hz|mah|mm|cm|w|watts?|mp|ms|oz|lbs?|pounds?|%|cores?|products?|euros?)(?![a-z])"
        + @"|\s*(?:ק[""״]ג|קילו|גרם|ג['׳]?יגה|טרה|שעות|שעה|דקות|ימים|אינץ|מגה|כיל|كيلو|كغ|غرام|جرام|جيجا|غيغا|تيرا|ساعات|ساعة|دقائق|دقيقة|أيام|بوصة|إنش|انش|ميجا))";

    private const string Currency = @"\s*(?:[$₪]|שקל|ש[""״]?ח|דולר|شيكل|شيقل|دولار)";
    private const string Gap = @"[\s:\-־]*"; // "עד 800", "פחות מ-800"

    private static readonly Regex Between = Create(
        @"\b(?:between|from)\s+" + Named("min") + @"\s*(?:and|to|-)\s*" + Named("max") + NotAUnit
        + @"|(?<!\p{L})(?:בין|بين|من)" + Gap + Named("min") + $"(?:{Currency})?" + @"\s*(?:ל|עד|و|إلى|الى|حتى)" + Gap + Named("max") + NotAUnit);
    private static readonly Regex Below = Create(
        @"\b(?:under|below|less than|cheaper than)\s+" + Named("max") + NotAUnit
        + @"|(?<!\p{L})(?<!(?:לא|لا|ليس)\s)(?:מתחת ל|פחות מ|זול מ|זולה מ|تحت|أقل من|اقل من|أرخص من|ارخص من)" + Gap + Named("max") + NotAUnit);
    private static readonly Regex AtMost = Create(
        @"\b(?:up to|at most|no more than|not more than|maximum(?: of)?|max|within|budget(?: is| of)?:?)\s+" + Named("max") + NotAUnit
        + @"|\$\s*(?<max>(?>\d[\d,]*(?:\.\d+)?))(?<maxk>k\b)?\s*(?:or less|max|maximum|budget)\b"
        + @"|(?<!\p{L})(?:עד|לא יותר מ|מקסימום|תקציב(?: שלי)?(?: הוא)?(?: של)?|حتى|بحد أقصى|ليس أكثر من|لا أكثر من|لا (?:ي|ت)زيد عن|لا (?:ي|ت)تجاوز|(?:ب)?ميزانية|ميزانيتي)"
        + Gap + Named("max") + NotAUnit);
    // A minimum needs a currency, because "at least 16" usually means memory.
    private static readonly Regex AtLeast = Create(
        @"\b(?:over|above|more than|at least|from)\s+(?=[$₪])" + Named("min")
        + @"|(?<!\p{L})(?<!(?:לא|لا|ليس)\s)(?:מעל|יותר מ|לפחות|فوق|أكثر من|اكثر من|على الأقل)" + Gap + Named("min") + Currency);

    public decimal? Min { get; private set; }
    public decimal? Max { get; private set; }
    private bool _maxIsExcluded; // "under $800" does not include exactly $800

    public bool Allows(decimal price)
    {
        if (Min != null && price < Min)
        {
            return false;
        }
        return Max == null || (_maxIsExcluded ? price < Max : price <= Max);
    }

    public static PriceLimit Find(string question)
    {
        question = UseEnglishDigits(question);
        var limit = new PriceLimit();
        var between = Between.Match(question);
        if (between.Success)
        {
            limit.Min = Read(between, "min");
            limit.Max = Read(between, "max");
            return limit;
        }

        var below = Below.Match(question);
        var atMost = AtMost.Match(question);
        if (below.Success)
        {
            limit.Max = Read(below, "max");
            limit._maxIsExcluded = true;
        }
        else if (atMost.Success)
        {
            limit.Max = Read(atMost, "max");
        }

        var atLeast = AtLeast.Match(question);
        if (atLeast.Success)
        {
            limit.Min = Read(atLeast, "min");
        }
        return limit;
    }

    // Arabic can write 800 as ٨٠٠.
    private static string UseEnglishDigits(string text)
    {
        return string.Concat(text.Select(c => char.IsDigit(c) ? (char)('0' + char.GetNumericValue(c)) : c));
    }

    private static string Named(string name)
    {
        return Number.Replace("{0}", name);
    }

    private static Regex Create(string pattern)
    {
        return new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static decimal? Read(Match match, string name)
    {
        var isNumber = decimal.TryParse(match.Groups[name].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var value);
        if (!isNumber || value > 1000000)
        {
            return null; // not a realistic price
        }
        return match.Groups[name + "k"].Success ? value * 1000 : value; // "$1.5k"
    }
}
