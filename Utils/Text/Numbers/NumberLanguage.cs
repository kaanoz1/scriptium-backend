namespace ScriptiumBackend.Utils.Text.Numbers;

/// <summary>Writes numbers out in one language, with every usual variant, and finds them in texts.</summary>
public abstract class NumberLanguage
{
    public const int Max = 999_999;

    public static readonly IReadOnlyList<NumberLanguage> All =
        [new EnglishNumbers(), new TurkishNumbers(), new GermanNumbers(), new SpanishNumbers(), new ChineseNumbers()];

    public abstract string Code { get; }

    /// <summary>Words that make a longer number together with the word next to them.</summary>
    public virtual IEnumerable<string> Parts => [];

    public static NumberLanguage? Of(string code) => All.FirstOrDefault(language => language.Code == code);

    public List<string> Spell(int number) => Variants(number).Distinct().ToList();

    /// <summary>A pattern of the written number that does not match a part of a longer number.</summary>
    public abstract string PatternOf(int number);

    protected abstract IEnumerable<string> Variants(int number);
}
