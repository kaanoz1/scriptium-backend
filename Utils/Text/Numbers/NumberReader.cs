using System.Globalization;
using System.Text.RegularExpressions;

namespace ScriptiumBackend.Utils.Text.Numbers;

/// <summary>Recognises numbers in a query, in digits or written out in any of the languages.</summary>
public static partial class NumberReader
{
    private const int MaxWords = 5;

    /// <summary>These are common words of another language.</summary>
    private static readonly string[] Ambiguous = ["once", "elf"];

    private static readonly Lazy<Dictionary<string, int>> Written = new(IndexWrittenNumbers);

    /// <summary>The number at the start of the words, with the count of words it takes.</summary>
    public static bool TryRead(ReadOnlySpan<string> words, out QueryNumber number, out int length)
    {
        length = 1;
        if (TryReadDigits(words[0], out number)) return true;

        for (length = Math.Min(MaxWords, words.Length); length > 0; length--)
        {
            if (!Written.Value.TryGetValue(KeyOf(string.Concat(words[..length])), out var value)) continue;
            number = new QueryNumber(value);
            return true;
        }

        return false;
    }

    [GeneratedRegex(@"^\(?(\d{1,3}(?:[.,]\d{3})+|\d{1,6})(?:['’]\p{L}*)?[.,;:?!)]*$")]
    private static partial Regex Digits();

    private static bool TryReadDigits(string word, out QueryNumber number)
    {
        number = default;
        var match = Digits().Match(word);
        if (!match.Success) return false;

        var value = match.Groups[1].Value.Where(char.IsDigit)
            .Aggregate(0L, (sum, c) => sum * 10 + CharUnicodeInfo.GetDecimalDigitValue(c));
        if (value is <= 0 or > NumberLanguage.Max) return false;

        number = new QueryNumber((int)value);
        return true;
    }

    /// <summary>
    /// Only numbers of more than one part: "yüz" is also "face" and "bin" is also a German word.
    /// </summary>
    private static Dictionary<string, int> IndexWrittenNumbers()
    {
        var teens = Enumerable.Range(11, 19).Where(n => n != 20);
        var simple = NumberLanguage.All.SelectMany(language => language.Parts).Select(KeyOf)
            .Except(teens.SelectMany(n => NumberLanguage.All.SelectMany(language => language.Spell(n))).Select(KeyOf))
            .Concat(Ambiguous)
            .ToHashSet();

        var numbers = new Dictionary<string, int>();
        var indexed = Enumerable.Range(11, 989).Concat(Enumerable.Range(2, 99).Select(n => n * 1000));
        foreach (var number in indexed)
        foreach (var key in NumberLanguage.All.SelectMany(language => language.Spell(number)).Select(KeyOf))
            if (!simple.Contains(key)) numbers.TryAdd(key, number);

        return numbers;
    }

    private static string KeyOf(string text) =>
        string.Concat(FoldedPattern.Fold(text).Where(char.IsLetterOrDigit));
}
