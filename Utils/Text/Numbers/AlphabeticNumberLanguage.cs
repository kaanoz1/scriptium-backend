namespace ScriptiumBackend.Utils.Text.Numbers;

/// <summary>A language that writes numbers with words of Latin letters.</summary>
public abstract class AlphabeticNumberLanguage : NumberLanguage
{
    private const string Separator = "[ -]?";

    public override string PatternOf(int number)
    {
        var parts = Parts.Where(part => part != "").Distinct().ToList();
        var before = Alternatives(parts.Except(Spell(1)));
        var after = Alternatives(parts);
        var end = TakesSuffixes(number) ? "" : @"(?!\w)";

        return $@"(?<!\w)(?<!(?<!\w)(?:{before})[ -])(?:{Alternatives(Spell(number))}){end}(?![ -](?:{after})(?!\w))";
    }

    /// <summary>A pattern of the texts, the longest first.</summary>
    public static string Alternatives(IEnumerable<string> texts) => string.Join('|', texts
        .OrderByDescending(text => text.Length)
        .Select(text => string.Join(Separator, text.Split(' ').Select(Spelled))));

    protected virtual bool TakesSuffixes(int number) => false;

    /// <summary>Every head with every spelling of the rest, or the heads alone when nothing is left.</summary>
    protected IEnumerable<string> WithRest(IEnumerable<string> heads, int rest, params string[] links) =>
        heads.SelectMany(head => rest == 0
            ? [head]
            : Variants(rest).SelectMany(tail => links.Select(link => head + link + tail)));

    protected static string Join(string first, string second) => $"{first} {second}".Trim();

    /// <summary>Accents count here, as in "on" (ten) and "ön" (front); only the case of "i" needs help.</summary>
    private static string Spelled(string word) => string.Concat(word.Select(c => c switch
    {
        'i' or 'ı' => "[iıİI]",
        'ß' => "(?:ß|ss)",
        _ => c.ToString(),
    }));
}
