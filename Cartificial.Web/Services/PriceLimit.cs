using System.Globalization;
using System.Text.RegularExpressions;

namespace Cartificial.Web.Services;

// Finds a price limit in a question, for example "under $800" or "between $300 and $600".
// The server uses it to check the AI's recommendations.
public class PriceLimit
{
    // (?>...) reads the whole number at once, so "800" is never read as "80".
    private const string Number = @"\$?\s*(?<{0}>(?>\d[\d,]*(?:\.\d+)?))(?<{0}k>k\b)?";

    // "under 2 kg" or "less than 10 hours" is not a price.
    private const string NotAUnit = @"(?!\s*(?:kg|g|grams?|gb|tb|mb|inch(?:es)?|""|hours?|hrs?|h|minutes?|days?|weeks?|months?"
        + @"|years?|hz|mah|mm|cm|w|watts?|mp|ms|oz|lbs?|pounds?|%|cores?|products?|euros?|shekels?|nis|ils)(?![a-z]))";

    private static readonly Regex Between = Create(
        @"\b(?:between|from)\s+" + Named("min") + @"\s*(?:and|to|-)\s*" + Named("max") + NotAUnit);
    private static readonly Regex Below = Create(
        @"\b(?:under|below|less than|cheaper than)\s+" + Named("max") + NotAUnit);
    private static readonly Regex AtMost = Create(
        @"\b(?:up to|at most|no more than|not more than|maximum(?: of)?|max|within|budget(?: is| of)?:?)\s+" + Named("max") + NotAUnit
        + @"|\$\s*(?<max>(?>\d[\d,]*(?:\.\d+)?))(?<maxk>k\b)?\s*(?:or less|max|maximum|budget)\b");
    // A minimum needs a $ sign, because "at least 16" usually means memory.
    private static readonly Regex AtLeast = Create(
        @"\b(?:over|above|more than|at least|from)\s+(?=\$)" + Named("min"));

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
