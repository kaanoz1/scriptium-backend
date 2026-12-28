using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ScriptiumBackend.Utils.Text;

/// <summary>
/// Builds case-insensitive regular expressions that ignore the accents of Latin letters, so that
/// "sabir" finds "sabır" and the other way round. The syntax is valid both in .NET and in
/// PostgreSQL, where the trigram index on the text serves it.
/// </summary>
public static class FoldedPattern
{
    public const int MaxTerms = 8;

    private const string Apostrophes = "'’‘ʼʿʾ`´";

    private static readonly Dictionary<char, string> Classes = new()
    {
        ['a'] = "[aâáàäãåā]",
        ['c'] = "[cçćč]",
        ['d'] = "[dḍ]",
        ['e'] = "[eéèêëē]",
        ['g'] = "[gğġ]",
        ['h'] = "[hḥḫ]",
        // The case of these two does not fold: "İ" and "I" are listed next to "ı" and "i".
        ['i'] = "[iıİIíìîïī]",
        ['n'] = "[nñ]",
        ['o'] = "[oöóòôõō]",
        ['s'] = "[sşṣš]",
        ['t'] = "[tṭ]",
        ['u'] = "[uüúùûū]",
        ['y'] = "[yý]",
        ['z'] = "[zẓž]",
    };

    /// <summary>One pattern per word of the query; words without a letter or digit are dropped.</summary>
    public static List<string> Terms(string query) => query
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        .Select(word => word.Trim([.. Apostrophes, '.', ',', ';', ':', '?', '!', '(', ')', '-']))
        .Where(word => word.Any(char.IsLetterOrDigit))
        .Distinct()
        .Take(MaxTerms)
        .Select(Of)
        .ToList();

    public static string Of(string word)
    {
        var pattern = new StringBuilder();
        foreach (var c in Fold(word))
        {
            if (Classes.TryGetValue(c, out var letters)) pattern.Append(letters);
            else if (Apostrophes.Contains(c)) pattern.Append('[').Append(Apostrophes).Append("]?");
            else if (char.IsLetterOrDigit(c)) pattern.Append(c);
            else pattern.Append('\\').Append(c);
        }

        return pattern
            .Replace($"{Classes['s']}{Classes['s']}", "(?:ss|ß)")
            // "kuran" finds "Kur'an" too.
            .Replace($"r{Classes['a']}{Classes['n']}", $"r[{Apostrophes}]?{Classes['a']}{Classes['n']}")
            .ToString();
    }

    public static string Fold(string word)
    {
        var folded = new StringBuilder();
        foreach (var c in word.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            folded.Append(c switch { 'ı' => "i", 'ß' => "ss", _ => c.ToString() });
        }

        return folded.ToString().Normalize(NormalizationForm.FormC);
    }

    public static Regex ToRegex(string pattern) =>
        new(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Ranges of the text that match any of the patterns, in order and without overlaps.</summary>
    public static List<(int Start, int End)> FindMatches(string text, IEnumerable<Regex> patterns)
    {
        var ranges = new List<(int Start, int End)>();
        foreach (var (start, end) in patterns
                     .SelectMany(p => p.Matches(text))
                     .Select(m => (Start: m.Index, End: m.Index + m.Length))
                     .OrderBy(r => r.Start).ThenByDescending(r => r.End))
        {
            if (ranges.Count > 0 && start < ranges[^1].End)
                ranges[^1] = (ranges[^1].Start, Math.Max(ranges[^1].End, end));
            else ranges.Add((start, end));
        }

        return ranges;
    }
}
