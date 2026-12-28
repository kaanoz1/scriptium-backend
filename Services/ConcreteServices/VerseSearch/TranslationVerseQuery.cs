using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ScriptiumBackend.Db;
using ScriptiumBackend.Dto.Derived.Islam.Hadith.ArabicOnly;
using ScriptiumBackend.Utils.Text;

namespace ScriptiumBackend.Services.ConcreteServices.VerseSearch;

/// <summary>Finds words and numbers in the translations and shows the best match of each language.</summary>
public sealed class TranslationVerseQuery : VerseQuery
{
    private readonly SearchTerms _terms;

    private readonly List<Regex> _wholeWords;

    private readonly Dictionary<string, List<Regex>> _patterns = [];

    public TranslationVerseQuery(string text, string locale) : base(text, locale)
    {
        _terms = new SearchTerms(text);
        _wholeWords = _terms.Words.Select(word => FoldedPattern.ToRegex($@"\b(?:{word})\b")).ToList();
    }

    public override bool IsSearchable => !_terms.IsEmpty && (IsLongEnough || _terms.HasNumbers);

    /// <summary>
    /// Order: the reader's language first, then whole words before parts of words, then short texts.
    /// The anchor alone uses the trigram index; the other terms only filter its results.
    /// </summary>
    public override Task<List<VerseHit>> Find(ScriptiumDbContext db, int skip, int take)
    {
        var anchor = _terms.Anchor;
        var others = _terms.Words.Where(word => word != anchor).ToArray();
        var wholeWords = _terms.Words.Select(word => $@"\m(?:{word})\M").ToArray();
        var (en, tr, de, es, zh, other) = (_terms.NumbersIn("en"), _terms.NumbersIn("tr"), _terms.NumbersIn("de"),
            _terms.NumbersIn("es"), _terms.NumbersIn("zh"), _terms.NumbersIn(""));

        return db.Database.SqlQuery<VerseHit>($"""
            WITH found AS (
                SELECT vt.i_q_verse_id AS verse_id, length(u.text) AS len,
                       (l.code = {Locale})::int * 2 + (u.text ~* ALL({wholeWords}))::int AS score
                FROM "a_translationUnit" u
                JOIN i_q_verse_translation vt ON vt.id = u.id
                JOIN a_translation t ON t.id = vt.i_q_translation_id
                JOIN s_language l ON l.id = t.s_language_id
                WHERE u.text ~* {anchor} AND u.text ~* ALL({others})
                  AND u.text ~* ALL(CASE l.code WHEN 'en' THEN {en} WHEN 'tr' THEN {tr} WHEN 'de' THEN {de}
                                                WHEN 'es' THEN {es} WHEN 'zh' THEN {zh} ELSE {other} END)
            )
            SELECT verse_id AS "VerseId", (count(*) OVER ())::int AS "Total"
            FROM found
            GROUP BY verse_id
            ORDER BY max(score * 100000 - len) DESC, verse_id
            LIMIT {take} OFFSET {skip}
            """).ToListAsync();
    }

    public override IEnumerable<FoundTranslation> Choose(IEnumerable<FoundTranslation> translations) => translations
        .Where(t => PatternsIn(t.Language).All(pattern => pattern.IsMatch(t.Text)))
        .GroupBy(t => t.Language)
        .Select(sameLanguage => sameLanguage.OrderByDescending(HasWholeWords).ThenBy(t => t.Id).First())
        .OrderByDescending(t => t.Language == Locale)
        .ThenBy(t => t.Id);

    public override List<TextRange> HighlightVerse(string text) => [];

    public override List<TextRange> HighlightTranslation(FoundTranslation translation) =>
        ToTextRanges(FoldedPattern.FindMatches(translation.Text, PatternsIn(translation.Language)));

    private bool HasWholeWords(FoundTranslation translation) =>
        _wholeWords.All(word => word.IsMatch(translation.Text));

    private List<Regex> PatternsIn(string language)
    {
        if (!_patterns.TryGetValue(language, out var patterns))
        {
            patterns = _terms.Words.Concat(_terms.NumbersIn(language)).Select(FoldedPattern.ToRegex).ToList();
            _patterns.Add(language, patterns);
        }

        return patterns;
    }
}
