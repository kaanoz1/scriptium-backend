using Microsoft.EntityFrameworkCore;
using ScriptiumBackend.Model.Derived.Islam.Quranic;

namespace ScriptiumBackend.Controllers.Islam.Quran;

/// <summary>Shared includes for the Qur'an controllers.</summary>
public static class QuranQueries
{
    public static IQueryable<Chapter> IncludeNames(this IQueryable<Chapter> chapters) => chapters
        .Include(c => c.Meanings).ThenInclude(m => m.Language)
        .Include(c => c.Transliterations).ThenInclude(t => t.Language);

    /// <summary>The chapter, words and translations of the verses with everything that belongs to them.</summary>
    public static IQueryable<Verse> IncludeEverything(this IQueryable<Verse> verses) => verses
        .Include(v => v.Chapter).ThenInclude(c => c.Meanings).ThenInclude(m => m.Language)
        .Include(v => v.Chapter).ThenInclude(c => c.Transliterations).ThenInclude(t => t.Language)
        .Include(v => v.Words).ThenInclude(w => w.Roots)
        .Include(v => v.Words).ThenInclude(w => w.Meanings).ThenInclude(m => m.Language)
        .Include(v => v.Words).ThenInclude(w => w.Transliterations).ThenInclude(t => t.Language)
        .Include(v => v.Transliterations).ThenInclude(t => t.Language)
        .Include(v => v.Translations).ThenInclude(t => t.Footnotes)
        .Include(v => v.Translations).ThenInclude(t => t.Language)
        .Include(v => v.Translations).ThenInclude(t => t.Translation).ThenInclude(t => t.Authors)
            .ThenInclude(a => a.NameTranslations).ThenInclude(nt => nt.Language)
        .Include(v => v.Translations).ThenInclude(t => t.Translation).ThenInclude(t => t.Authors)
            .ThenInclude(a => a.Language)
        .Include(v => v.Translations).ThenInclude(t => t.Translation).ThenInclude(t => t.Language);

    /// <summary>What a search result shows of a translated verse.</summary>
    public static IQueryable<VerseTranslation> IncludeForSearchResult(this IQueryable<VerseTranslation> translations) =>
        translations
            .Include(vt => vt.Footnotes)
            .Include(vt => vt.Translation).ThenInclude(t => t.Language)
            .Include(vt => vt.Translation).ThenInclude(t => t.Authors).ThenInclude(a => a.Language)
            .Include(vt => vt.Translation).ThenInclude(t => t.Authors)
                .ThenInclude(a => a.NameTranslations).ThenInclude(nt => nt.Language)
            .Include(vt => vt.Verse).ThenInclude(v => v.Chapter)
                .ThenInclude(c => c.Meanings).ThenInclude(m => m.Language)
            .Include(vt => vt.Verse).ThenInclude(v => v.Chapter)
                .ThenInclude(c => c.Transliterations).ThenInclude(t => t.Language)
            .Include(vt => vt.Verse).ThenInclude(v => v.Transliterations).ThenInclude(t => t.Language);
}
