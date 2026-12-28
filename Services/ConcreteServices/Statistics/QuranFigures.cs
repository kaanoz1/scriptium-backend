using Microsoft.EntityFrameworkCore;
using ScriptiumBackend.Db;
using ScriptiumBackend.Dto.Derived.Islam.Quranic.Root;
using ScriptiumBackend.Dto.Statistics;

namespace ScriptiumBackend.Services.ConcreteServices.Statistics;

/// <summary>Figures of the Qur'an and its translations.</summary>
public class QuranFigures(ScriptiumDbContext db)
{
    private const int TopRootCount = 10;
    private const int ExtremesLength = 5;

    public async Task<QuranTotals> Totals() => new()
    {
        Chapters = await db.QChapters.CountAsync(),
        Verses = await db.QVerses.CountAsync(v => v.Number > 0),
        Words = await db.QWords.CountAsync(w => w.Verse.Number > 0),
        Roots = await db.QRoots.CountAsync(),
        Translations = await db.QTranslations.CountAsync(),
        TranslationLanguages = await db.QTranslations.Select(t => t.Language.Id).Distinct().CountAsync(),
        Authors = await db.QTranslations.SelectMany(t => t.Authors).Select(a => a.Id).Distinct().CountAsync(),
        VerseTranslations = await db.QVerseTranslations.CountAsync(),
        Transliterations = await db.QChapters.SelectMany(c => c.Transliterations).CountAsync()
                           + await db.QVerses.SelectMany(v => v.Transliterations).CountAsync()
                           + await db.QWords.SelectMany(w => w.Transliterations).CountAsync(),
    };

    public async Task<QuranStatistics> Statistics()
    {
        var verses = VerseLengths();

        return new QuranStatistics
        {
            GeneratedAt = DateTime.UtcNow,
            Chapters = await ChapterLengths().ToListAsync(),
            TopRoots = await TopRoots().ToListAsync(),
            LongestVerses = await verses
                .OrderByDescending(v => v.WordCount).ThenBy(v => v.Chapter).ThenBy(v => v.Verse)
                .Take(ExtremesLength)
                .ToListAsync(),
            ShortestVerses = await verses
                .OrderBy(v => v.WordCount).ThenBy(v => v.Text.Length).ThenBy(v => v.Chapter).ThenBy(v => v.Verse)
                .Take(ExtremesLength)
                .ToListAsync(),
            TranslationLanguages = await TranslationLanguages().ToListAsync(),
        };
    }

    private IQueryable<ChapterLength> ChapterLengths() => db.QChapters.AsNoTracking()
        .OrderBy(c => c.Sequence)
        .Select(c => new ChapterLength
        {
            Sequence = c.Sequence,
            Name = c.Name,
            VerseCount = c.Verses.Count(v => v.Number > 0),
            WordCount = c.Verses.Where(v => v.Number > 0).SelectMany(v => v.Words).Count(),
        });

    private IQueryable<VerseLength> VerseLengths() => db.QVerses.AsNoTracking()
        .Where(v => v.Number > 0)
        .Select(v => new VerseLength
        {
            Chapter = v.Chapter.Sequence,
            Verse = v.Number,
            WordCount = v.Words.Count,
            Text = v.Simple,
        });

    private IQueryable<WithWordCount> TopRoots() => db.QRoots.AsNoTracking()
        .Select(r => new WithWordCount { Latin = r.TextInLatin, Text = r.Text, Occurrences = r.Words.Count })
        .OrderByDescending(r => r.Occurrences).ThenBy(r => r.Latin)
        .Take(TopRootCount);

    private IQueryable<LanguageCount> TranslationLanguages() => db.QTranslations.AsNoTracking()
        .GroupBy(t => new { t.Language.Code, t.Language.Name, t.Language.EnglishName })
        .Select(g => new LanguageCount
        {
            Language = new Dto.Sealed.Language.Plain
            {
                Code = g.Key.Code,
                Name = g.Key.Name,
                NameEnglish = g.Key.EnglishName,
            },
            Count = g.Count(),
        })
        .OrderByDescending(l => l.Count);
}
