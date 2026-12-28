using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ScriptiumBackend.Db;
using ScriptiumBackend.Dto.Derived.Islam.Hadith.ArabicOnly;
using ScriptiumBackend.Utils.Text;

namespace ScriptiumBackend.Services.ConcreteServices.VerseSearch;

/// <summary>Finds words in the Arabic text and shows one translation for the reader.</summary>
public sealed class ArabicVerseQuery(string text, string locale) : VerseQuery(text, locale)
{
    private const short DefaultTranslationId = 1;

    private readonly List<string> _words = ArabicNormalizer.Normalize(text)
        .Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Distinct().Take(FoldedPattern.MaxTerms).ToList();

    public override bool IsSearchable => IsLongEnough && _words.Count > 0;

    /// <summary>Verses in the order of the Qur'an. The letters are folded as in <see cref="ArabicNormalizer"/>.</summary>
    public override Task<List<VerseHit>> Find(ScriptiumDbContext db, int skip, int take)
    {
        var patterns = _words.Select(word => $"%{word}%").ToArray();

        return db.Database.SqlQuery<VerseHit>($"""
            SELECT id AS "VerseId", (count(*) OVER ())::int AS "Total"
            FROM i_q_verse
            WHERE translate(simple_clean, 'أإآٱىةؤئ', 'اااايهوي') LIKE ALL({patterns})
            ORDER BY id
            LIMIT {take} OFFSET {skip}
            """).ToListAsync();
    }

    public override IEnumerable<FoundTranslation> Choose(IEnumerable<FoundTranslation> translations) => translations
        .OrderByDescending(t => t.Language == Locale)
        .ThenByDescending(t => t.Id == DefaultTranslationId)
        .ThenBy(t => t.Id)
        .Take(1);

    /// <summary>The words in the diacritised text, each extended over the marks of its last letter.</summary>
    public override List<TextRange> HighlightVerse(string text)
    {
        var (normalized, map) = ArabicNormalizer.NormalizeWithMap(text);
        var ranges = FoldedPattern.FindMatches(normalized, _words.Select(word => new Regex(Regex.Escape(word))));
        return ToTextRanges(ranges.Select(range => (map[range.Start], EndWithMarks(map[range.End - 1] + 1))));

        int EndWithMarks(int end)
        {
            while (end < text.Length && ArabicNormalizer.IsDiacritic(text[end])) end++;
            return end;
        }
    }

    public override List<TextRange> HighlightTranslation(FoundTranslation translation) => [];
}
