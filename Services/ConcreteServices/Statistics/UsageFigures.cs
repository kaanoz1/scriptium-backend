using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ScriptiumBackend.Classes.ResponseClasses.Statistics;
using ScriptiumBackend.Db;
using ScriptiumBackend.Dto.Statistics;
using ScriptiumBackend.Model.Util;
using ScriptiumBackend.Utils;

namespace ScriptiumBackend.Services.ConcreteServices.Statistics;

/// <summary>Anonymous, aggregate reading activity.</summary>
public class UsageFigures(ScriptiumDbContext db)
{
    private const int TopPageCount = 10;
    private const int OverviewDays = 30;
    private const int PageDays = 365;

    public async Task<UsageStatistics> Statistics()
    {
        var now = DateTime.UtcNow;
        var visits = VisitsOf(PageVisits.OfAnyPage());
        var daily = WithEmptyDays(await VisitsByDay(visits, now, OverviewDays), now, OverviewDays);

        return new UsageStatistics
        {
            GeneratedAt = now,
            TotalFetches = await visits.CountAsync(),
            TrackedPages = await visits.CountPages(),
            WindowTotal = daily.Sum(d => d.Count),
            Daily = daily,
            TopVerses = await db.CacheRecords.TopVerses(TopPageCount),
            TopChapters = await db.CacheRecords.TopChapters(TopPageCount),
        };
    }

    public Task<PageUsage> OfChapter(int chapter) => OfPage(PageVisits.OfChapter(chapter));

    /// <summary>Null when there is no such verse.</summary>
    public async Task<PageUsage?> OfVerse(int chapter, int verse)
    {
        var exists = await db.QVerses.AnyAsync(v => v.Chapter.Sequence == chapter && v.Number == verse);
        return exists ? await OfPage(PageVisits.OfVerse(chapter, verse)) : null;
    }

    private async Task<PageUsage> OfPage(Expression<Func<CacheRecord, bool>> page)
    {
        var now = DateTime.UtcNow;
        var visits = VisitsOf(page);

        return new PageUsage
        {
            GeneratedAt = now,
            Total = await visits.CountAsync(),
            Daily = await VisitsByDay(visits, now, PageDays),
        };
    }

    private IQueryable<CacheRecord> VisitsOf(Expression<Func<CacheRecord, bool>> pages) =>
        db.CacheRecords.AsNoTracking().Where(pages);

    /// <summary>Visits per UTC day of the last <paramref name="days"/> days, today included.</summary>
    private static async Task<List<DayRecord>> VisitsByDay(IQueryable<CacheRecord> visits, DateTime now, int days)
    {
        var start = now.Date.AddDays(1 - days);
        var counts = await visits
            .Where(r => r.FetchedAt >= start)
            .GroupBy(r => r.FetchedAt.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .OrderBy(d => d.Day)
            .ToListAsync();

        return counts.Select(d => new DayRecord { Date = DateOnly.FromDateTime(d.Day), Count = d.Count }).ToList();
    }

    private static List<DayRecord> WithEmptyDays(List<DayRecord> visited, DateTime now, int days)
    {
        var counts = visited.ToDictionary(d => d.Date, d => d.Count);
        var firstDay = DateOnly.FromDateTime(now).AddDays(1 - days);

        return Enumerable.Range(0, days)
            .Select(firstDay.AddDays)
            .Select(date => new DayRecord { Date = date, Count = counts.GetValueOrDefault(date) })
            .ToList();
    }
}
