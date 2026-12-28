using Microsoft.EntityFrameworkCore;
using ScriptiumBackend.Controllers.Islam.Hadith.ArabicOnly;
using ScriptiumBackend.Db;
using ScriptiumBackend.Dto.Statistics;
using ScriptiumBackend.Model.Derived.Islam.Hadith.ArabicOnly;

namespace ScriptiumBackend.Services.ConcreteServices.Statistics;

/// <summary>Figures of the hadith corpus and its narrators.</summary>
public class HadithFigures(ScriptiumDbContext db)
{
    private const int ListLength = 10;

    public async Task<HadithTotals> Totals() => new()
    {
        Books = await db.HAoBooks.CountAsync(),
        Categories = await db.HAoBookCategories.CountAsync(c => c.Books.Any()),
        Hadiths = await db.HAoHadiths.CountAsync(),
        Chains = await db.HAoSanads.CountAsync(),
        Narrators = await db.HAoNarrators.CountAsync(n => !n.IsStub),
        Scholars = await db.HAoScholars.CountAsync(),
        Statements = await db.HAoScholarStatements.CountAsync(),
        Topics = await db.HAoTopics.CountAsync(),
        MeaningGroups = await db.HAoMeaningGroups.CountAsync(),
        QuranQuotes = await db.HAoHadithQuranQuotes.CountAsync(q => q.Chapter != null),
    };

    public async Task<HadithStatistics> Statistics() => new()
    {
        GeneratedAt = DateTime.UtcNow,
        GradeDistribution = await db.HAoHadiths.GradeDistribution(),
        LargestBooks = await db.HAoBooks.AsNoTracking()
            .OrderByDescending(b => b.HadithCount).ThenBy(b => b.Id)
            .Take(ListLength).ToPlain().ToListAsync(),
        Categories = await db.HAoBookCategories.AsNoTracking()
            .Where(c => c.Books.Any())
            .Select(c => new CategorySize
            {
                Id = c.Id,
                Name = c.Name,
                BookCount = c.Books.Count,
                HadithCount = c.Books.Sum(b => b.HadithCount),
            })
            .OrderByDescending(c => c.HadithCount)
            .ToListAsync(),
        MostMentionedNarrators = await MostMentionedNarrators(),
        MostQuotedVerses = await MostQuotedVerses(),
        MostQuotingHadiths = await MostQuotingHadiths(),
    };

    private async Task<List<NarratorMentionCount>> MostMentionedNarrators()
    {
        var counts = await db.HAoHadithNarratorMentions
            .GroupBy(m => EF.Property<int?>(m, ForeignKeys.Narrator))
            .Where(g => g.Key != null)
            .Select(g => new { Id = g.Key!.Value, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Id)
            .Take(ListLength)
            .ToListAsync();

        var ids = counts.Select(c => c.Id).ToList();
        var narrators = await db.HAoNarrators.AsNoTracking()
            .Where(n => ids.Contains(n.Id)).ToPlain().ToDictionaryAsync(n => n.Id);

        return counts.Select(c => new NarratorMentionCount { Narrator = narrators[c.Id], Count = c.Count }).ToList();
    }

    private async Task<List<VerseCount>> MostQuotedVerses()
    {
        var ranges = await db.HAoHadithQuranQuotes
            .Where(q => q.Chapter != null && q.VerseStart != null && q.VerseEnd != null)
            .GroupBy(q => new { q.Chapter, q.VerseStart, q.VerseEnd })
            .Select(g => new
            {
                Chapter = (int)g.Key.Chapter!, Start = (int)g.Key.VerseStart!, End = (int)g.Key.VerseEnd!,
                Count = g.Count(),
            })
            .ToListAsync();

        return ranges
            .Where(r => r.End >= r.Start)
            .SelectMany(r => Enumerable.Range(r.Start, r.End - r.Start + 1)
                .Select(verse => (r.Chapter, Verse: verse, r.Count)))
            .GroupBy(x => (x.Chapter, x.Verse))
            .Select(g => new VerseCount { Chapter = g.Key.Chapter, Verse = g.Key.Verse, Count = g.Sum(x => x.Count) })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Chapter).ThenBy(x => x.Verse)
            .Take(ListLength)
            .ToList();
    }

    private async Task<List<QuotingHadith>> MostQuotingHadiths()
    {
        var counts = await db.HAoHadithQuranQuotes
            .Where(q => q.Chapter != null)
            .GroupBy(q => EF.Property<int>(q, ForeignKeys.Hadith))
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Id)
            .Take(ListLength)
            .ToListAsync();

        var ids = counts.Select(c => c.Id).ToList();
        var hadiths = await db.HAoHadiths.AsNoTracking()
            .Where(h => ids.Contains(h.Id))
            .Select(h => new { h.Id, h.Number, BookId = h.Book.Id })
            .ToDictionaryAsync(h => h.Id);

        var bookIds = hadiths.Values.Select(h => h.BookId).ToList();
        var books = await db.HAoBooks.AsNoTracking()
            .Where(b => bookIds.Contains(b.Id)).ToPlain().ToDictionaryAsync(b => b.Id);

        return counts.Select(c => new QuotingHadith
        {
            Book = books[hadiths[c.Id].BookId],
            Number = hadiths[c.Id].Number,
            Count = c.Count,
        }).ToList();
    }
}
