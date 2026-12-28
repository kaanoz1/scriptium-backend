using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScriptiumBackend.Classes.ResponseClasses.Statistics;
using ScriptiumBackend.Db;
using ScriptiumBackend.Dto.Derived.Islam.Quranic.Chapter;
using ScriptiumBackend.Dto.Derived.Islam.Quranic.Verse;
using ScriptiumBackend.Model.Derived.Islam.Quranic;
using ScriptiumBackend.Model.Util;
using ScriptiumBackend.Services.ServiceInterfaces;
using ScriptiumBackend.Utils;
using Quranic = ScriptiumBackend.Dto.Derived.Islam.Quranic;

namespace ScriptiumBackend.Controllers.Islam.Quran;

[ApiController, Route("api/islam/quranic")]
public class StatisticsController(
    ScriptiumDbContext db,
    ILogger<StatisticsController> logger,
    ICacheService cacheService) : CachedControllerBase(cacheService, logger)
{
    private const int TopLimit = 50;
    private const int DayHistoryLimit = 365;

    private static readonly TimeSpan CacheLifetime = TimeSpan.FromDays(1);

    [HttpGet("verses/top")]
    public Task<IActionResult> GetTopVerses() =>
        Cached<TopFetchedCountStatisticsOf<Quranic.Verse.UpToQuran>>(async () =>
        {
            var statistics = new List<FetchCountStatisticsOf<Quranic.Verse.UpToQuran>>();
            foreach (var top in await db.CacheRecords.TopVerses(TopLimit))
            {
                if (await FindVerse(top.Chapter, top.Verse) is { } verse)
                    statistics.Add(new FetchCountStatisticsOf<Quranic.Verse.UpToQuran>(verse.UpToQuranDto(), top.Count));
            }

            return new TopFetchedCountStatisticsOf<Quranic.Verse.UpToQuran>(statistics);
        }, validFor: CacheLifetime);

    [HttpGet("verse/{chapterSequence}/{verseSequence}/daily")]
    public Task<IActionResult> GetVerseDailyStats(
        [FromRoute] int chapterSequence,
        [FromRoute] int verseSequence) =>
        Cached<DailyStatisticsOf<Quranic.Verse.UpToQuran>>(async () =>
            await FindVerse(chapterSequence, verseSequence) is { } verse
                ? new DailyStatisticsOf<Quranic.Verse.UpToQuran>(verse.UpToQuranDto(),
                    await DailyVisits(PageVisits.OfVerse(chapterSequence, verseSequence)))
                : null, validFor: CacheLifetime, notFound: "Verse not found.");

    [HttpGet("chapters/top")]
    public Task<IActionResult> GetTopChapters() =>
        Cached<TopFetchedCountStatisticsOf<Quranic.Chapter.Complete>>(async () =>
        {
            var statistics = new List<FetchCountStatisticsOf<Quranic.Chapter.Complete>>();
            foreach (var top in await db.CacheRecords.TopChapters(TopLimit))
            {
                if (await FindChapter(top.Chapter) is { } chapter)
                    statistics.Add(new FetchCountStatisticsOf<Quranic.Chapter.Complete>(chapter.ToCompleteDto(), top.Count));
            }

            return new TopFetchedCountStatisticsOf<Quranic.Chapter.Complete>(statistics);
        }, validFor: CacheLifetime);

    [HttpGet("chapter/{chapterSequence}/daily")]
    public Task<IActionResult> GetChapterDailyStats([FromRoute] int chapterSequence) =>
        Cached<DailyStatisticsOf<Quranic.Chapter.Complete>>(async () =>
            await FindChapter(chapterSequence) is { } chapter
                ? new DailyStatisticsOf<Quranic.Chapter.Complete>(chapter.ToCompleteDto(),
                    await DailyVisits(PageVisits.OfChapter(chapterSequence)))
                : null, validFor: CacheLifetime, notFound: "Chapter not found.");

    private Task<Verse?> FindVerse(int chapter, int verse) => db.QVerses
        .AsNoTracking()
        .AsSplitQuery()
        .IncludeEverything()
        .FirstOrDefaultAsync(v => v.Chapter.Sequence == chapter && v.Number == verse);

    private Task<Chapter?> FindChapter(int sequence) => db.QChapters
        .AsNoTracking()
        .IncludeNames()
        .FirstOrDefaultAsync(c => c.Sequence == sequence);

    private Task<List<DayRecord>> DailyVisits(Expression<Func<CacheRecord, bool>> page)
    {
        var start = DateTime.UtcNow.AddDays(-DayHistoryLimit);

        return db.CacheRecords
            .Where(page)
            .Where(r => r.FetchedAt >= start)
            .GroupBy(r => r.FetchedAt.Date)
            .Select(g => new DayRecord { Date = DateOnly.FromDateTime(g.Key), Count = g.Count() })
            .OrderBy(d => d.Date)
            .ToListAsync();
    }
}