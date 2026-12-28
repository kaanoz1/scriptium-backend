using ScriptiumBackend.Utils.Text.Numbers;

namespace ScriptiumBackend.Utils.Text;

/// <summary>
/// The words and numbers of a query. A number matches however a translation writes it: "19" finds
/// "on dokuz", "ondokuz" and "nineteen", and a number that is written out finds the others too.
/// Patterns of numbers depend on the language, because the Turkish "on" (10) is an English word.
/// </summary>
public sealed class SearchTerms
{
    private readonly List<QueryNumber> _numbers;

    public SearchTerms(string query)
    {
        var tokens = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var words = new List<string>();
        var numbers = new List<QueryNumber>();

        for (var i = 0; i < tokens.Length;)
        {
            if (NumberReader.TryRead(tokens.AsSpan(i), out var number, out var length))
            {
                numbers.Add(number);
                i += length;
            }
            else words.Add(tokens[i++]);
        }

        _numbers = numbers.Distinct().Take(FoldedPattern.MaxTerms).ToList();
        Words = FoldedPattern.Terms(string.Join(' ', words));
    }

    /// <summary>Patterns of the words, which are the same in every language.</summary>
    public List<string> Words { get; }

    public bool IsEmpty => Words.Count == 0 && _numbers.Count == 0;

    public bool HasNumbers => _numbers.Count > 0;

    /// <summary>
    /// A cheap PostgreSQL pattern that every result matches: a word, or else the number with fewer checks.
    /// </summary>
    public string Anchor => Words.MaxBy(word => word.Length) ?? _numbers[0].Anchor();

    public string[] NumbersIn(string language) => _numbers.Select(number => number.PatternIn(language)).ToArray();
}
