namespace ScriptiumBackend.Utils.Text.Numbers;

/// <summary>A number of a query, which matches however a translation writes it.</summary>
public readonly record struct QueryNumber(int Value)
{
    /// <summary>
    /// A cheap pattern for PostgreSQL that matches wherever the number does, in any language, and in more places.
    /// </summary>
    public string Anchor()
    {
        var written = SpellIn(NumberLanguage.All.OfType<AlphabeticNumberLanguage>());
        var characters = SpellIn(NumberLanguage.All.Where(language => language is not AlphabeticNumberLanguage));
        return $@"\m(?:{AlphabeticNumberLanguage.Alternatives(written)})|{Digits}|{string.Join('|', characters)}";
    }

    private string Digits => Value < 1000 ? $"{Value}" : $"{Value / 1000}[., ]?{Value % 1000:000}";

    /// <summary>In a language without a <see cref="NumberLanguage"/> only the digits match.</summary>
    public string PatternIn(string language)
    {
        // Digits in square or curly brackets number a verse or refer to a book.
        var digits = $@"(?<![\d.,:])(?:{Digits})(?![\d:]|[.,]\d)(?![^][{{}}]*[]}}])";
        return NumberLanguage.Of(language) is { } known ? $"{digits}|{known.PatternOf(Value)}" : digits;
    }

    private IEnumerable<string> SpellIn(IEnumerable<NumberLanguage> languages)
    {
        var value = Value;
        return languages.SelectMany(language => language.Spell(value)).Distinct();
    }
}
