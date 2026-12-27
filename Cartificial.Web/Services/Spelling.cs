namespace Cartificial.Web.Services;

// Finds the word a shopper probably meant: "labtop" becomes "laptop".
public static class Spelling
{
    // Returns null if no known word is similar enough.
    public static string? FindClosest(string typed, IEnumerable<string> knownWords)
    {
        typed = typed.ToLowerInvariant();

        // A longer word may contain more mistakes. In a very short word, any other letter is another word.
        var allowedMistakes = typed.Length < 4 ? 0 : typed.Length < 6 ? 1 : typed.Length < 9 ? 2 : 3;

        return knownWords
            .Where(known => Digits(known) == Digits(typed)) // "s25" is another model than "s24", not a mistake
            .Select(known => new { Word = known, Mistakes = CountMistakes(BySound(typed), BySound(known.ToLowerInvariant())) })
            .Where(known => known.Mistakes <= allowedMistakes)
            .MinBy(known => known.Mistakes)?.Word;
    }

    // How many letters must be added, removed, replaced or swapped with the next one
    // to turn one word into the other (Levenshtein distance).
    public static int CountMistakes(string a, string b)
    {
        // table[i, j] = mistakes between the first i letters of a and the first j letters of b
        var table = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++)
        {
            for (var j = 0; j <= b.Length; j++)
            {
                if (i == 0 || j == 0)
                {
                    table[i, j] = i + j; // one of them is empty: add all letters of the other
                    continue;
                }

                var replace = table[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                var addOrRemove = Math.Min(table[i - 1, j], table[i, j - 1]) + 1;
                table[i, j] = Math.Min(replace, addOrRemove);

                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                {
                    table[i, j] = Math.Min(table[i, j], table[i - 2, j - 2] + 1); // "snoy" and "sony"
                }
            }
        }
        return table[a.Length, b.Length];
    }

    // "ph" sounds like "f", so "hedfones" is close to "headphones".
    private static string BySound(string word)
    {
        return word.Replace("ph", "f");
    }

    private static string Digits(string word)
    {
        return string.Concat(word.Where(char.IsDigit));
    }
}
