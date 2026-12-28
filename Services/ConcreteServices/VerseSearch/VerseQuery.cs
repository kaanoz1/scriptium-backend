using ScriptiumBackend.Db;
using ScriptiumBackend.Dto.Derived.Islam.Hadith.ArabicOnly;
using ScriptiumBackend.Utils.Text;

namespace ScriptiumBackend.Services.ConcreteServices.VerseSearch;

/// <summary>A query for verses: it knows which verses it finds and which parts of their texts match.</summary>
public abstract class VerseQuery(string text, string locale)
{
    private const int MinLength = 2;

    protected string Locale { get; } = locale;

    protected bool IsLongEnough { get; } = text.Trim().Length >= MinLength;

    public abstract bool IsSearchable { get; }

    /// <param name="locale">The reader's language.</param>
    public static VerseQuery Parse(string text, string locale) => ArabicNormalizer.ContainsArabic(text)
        ? new ArabicVerseQuery(text, locale)
        : new TranslationVerseQuery(text, locale);

    public abstract Task<List<VerseHit>> Find(ScriptiumDbContext db, int skip, int take);

    /// <summary>The translations to show for a found verse, in order.</summary>
    public abstract IEnumerable<FoundTranslation> Choose(IEnumerable<FoundTranslation> translations);

    public abstract List<TextRange> HighlightVerse(string text);

    public abstract List<TextRange> HighlightTranslation(FoundTranslation translation);

    protected static List<TextRange> ToTextRanges(IEnumerable<(int Start, int End)> ranges) =>
        ranges.Select(range => new TextRange { Start = range.Start, End = range.End }).ToList();
}
