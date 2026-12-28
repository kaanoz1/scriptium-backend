using Microsoft.EntityFrameworkCore;
using ScriptiumBackend.Db;
using ScriptiumBackend.Dto.Derived.Islam.Hadith.ArabicOnly;
using ScriptiumBackend.Dto.Derived.Islam.Quranic.Chapter;
using ScriptiumBackend.Dto.Derived.Islam.Quranic.Verse;
using CompleteChapter = ScriptiumBackend.Dto.Derived.Islam.Quranic.Chapter.Complete;

namespace ScriptiumBackend.Services.ConcreteServices.VerseSearch;

/// <summary>Searches the translations, or the Arabic text, and returns every verse once.</summary>
public class VerseSearchService(ScriptiumDbContext db)
{
    public async Task<Paged<Match>> Search(VerseQuery query, int page, int pageSize)
    {
        var hits = query.IsSearchable ? await query.Find(db, (page - 1) * pageSize, pageSize) : [];

        return new Paged<Match>
        {
            Items = await Load(hits.Select(hit => (int)hit.VerseId).ToList(), query),
            Page = page,
            PageSize = pageSize,
            TotalCount = hits.FirstOrDefault()?.Total ?? 0,
        };
    }

    private async Task<List<Match>> Load(List<int> verseIds, VerseQuery query)
    {
        if (verseIds.Count == 0) return [];

        var verses = await db.QVerses.AsNoTracking()
            .Where(v => verseIds.Contains(v.Id))
            .Select(v => new { v.Id, v.Number, v.Simple, ChapterId = v.Chapter.Id })
            .ToDictionaryAsync(v => (int)v.Id);
        var chapters = await LoadChapters(verses.Values.Select(v => v.ChapterId).Distinct().ToList());
        var translations = await LoadTranslations(verseIds);

        return verseIds.Select(id => verses[id]).Select(verse => new Match
        {
            Chapter = chapters[verse.ChapterId],
            Sequence = verse.Number,
            Text = verse.Simple,
            Highlights = query.HighlightVerse(verse.Simple),
            Translations = query.Choose(translations[verse.Id]).Select(t => new TranslationMatch
            {
                Name = t.Name,
                Authors = t.Authors,
                Language = t.Language,
                Text = t.Text,
                Highlights = query.HighlightTranslation(t),
            }).ToList(),
        }).ToList();
    }

    private async Task<Dictionary<short, CompleteChapter>> LoadChapters(List<short> ids)
    {
        var chapters = await db.QChapters.AsNoTrackingWithIdentityResolution().AsSplitQuery()
            .Include(c => c.Meanings).ThenInclude(m => m.Language)
            .Include(c => c.Transliterations).ThenInclude(t => t.Language)
            .Where(c => ids.Contains(c.Id))
            .ToListAsync();

        return chapters.ToDictionary(c => c.Id, c => c.ToCompleteDto());
    }

    private async Task<ILookup<int, FoundTranslation>> LoadTranslations(List<int> verseIds)
    {
        var translations = await db.QVerseTranslations.AsNoTracking()
            .Where(vt => verseIds.Contains(vt.Verse.Id))
            .Select(vt => new FoundTranslation(vt.Verse.Id, vt.Translation.Id, vt.Translation.Name,
                vt.Translation.Authors.Select(a => a.Name).ToList(), vt.Translation.Language.Code, vt.Text))
            .ToListAsync();

        return translations.ToLookup(t => t.VerseId);
    }
}
