using System.Linq.Expressions;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ScriptiumBackend.Dto.Statistics;
using ScriptiumBackend.Model.Util;

namespace ScriptiumBackend.Utils;

/// <summary>
/// Tells which fetch records are visits of a page. A part of the URL is not enough:
/// "/verse/2/2" is also a part of "/verse/2/255" and of "/verse/2/2/daily".
/// </summary>
public static partial class PageVisits
{
    private const string Root = "/api/islam/quranic";
    private const string Plain = "/plain";

    private const string VersePattern = $@"^{Root}/verse/([0-9]+)/([0-9]+)({Plain})?(\?|$)";
    private const string ChapterPattern = $@"^{Root}/chapter/([0-9]+)({Plain})?(\?|$)";

    /// <summary>Pages of a single text or person; lists, sitemaps and statistics are not pages.</summary>
    private const string PagePattern =
        $@"^({Root}/(verse/[0-9]+/[0-9]+|chapter/[0-9]+|root/(?!list([/?]|$))[^/?]+)({Plain})?"
        + @"|/api/islam/hadith/ao/(book/[0-9]+|hadith/[0-9]+/[0-9]+|group/[0-9]+|topic/[0-9]+)"
        + @"|/api/islam/jarh-tadil/ao/(narrator|scholar)/[0-9]+)(\?|$)";

    [GeneratedRegex(VersePattern)]
    private static partial Regex VerseUrl();

    [GeneratedRegex(ChapterPattern)]
    private static partial Regex ChapterUrl();

    public static Expression<Func<CacheRecord, bool>> OfVerse(int chapter, int verse) =>
        Of($"{Root}/verse/{chapter}/{verse}");

    public static Expression<Func<CacheRecord, bool>> OfChapter(int chapter) =>
        Of($"{Root}/chapter/{chapter}");

    public static Expression<Func<CacheRecord, bool>> OfAnyPage() =>
        record => Regex.IsMatch(record.Cache.Url, PagePattern);

    /// <summary>Most visited verses. The plain and the full version of a verse are one page.</summary>
    public static async Task<List<VerseCount>> TopVerses(this IQueryable<CacheRecord> records, int limit) =>
        (await CountByUrl(records.Where(r => Regex.IsMatch(r.Cache.Url, VersePattern))))
        .Select(x => (Match: VerseUrl().Match(x.Url), x.Count))
        .Select(x => (Chapter: Number(x.Match, 1), Verse: Number(x.Match, 2), x.Count))
        .GroupBy(x => (x.Chapter, x.Verse))
        .Select(g => new VerseCount { Chapter = g.Key.Chapter, Verse = g.Key.Verse, Count = g.Sum(x => x.Count) })
        .OrderByDescending(x => x.Count).ThenBy(x => x.Chapter).ThenBy(x => x.Verse)
        .Take(limit)
        .ToList();

    /// <summary>Most visited chapters. The plain and the full version of a chapter are one page.</summary>
    public static async Task<List<ChapterCount>> TopChapters(this IQueryable<CacheRecord> records, int limit) =>
        (await CountByUrl(records.Where(r => Regex.IsMatch(r.Cache.Url, ChapterPattern))))
        .Select(x => (Chapter: Number(ChapterUrl().Match(x.Url), 1), x.Count))
        .GroupBy(x => x.Chapter)
        .Select(g => new ChapterCount { Chapter = g.Key, Count = g.Sum(x => x.Count) })
        .OrderByDescending(x => x.Count).ThenBy(x => x.Chapter)
        .Take(limit)
        .ToList();

    /// <summary>Number of different pages among the records.</summary>
    public static Task<int> CountPages(this IQueryable<CacheRecord> records) =>
        records.Select(r => r.Cache.Url.Replace(Plain, "")).Distinct().CountAsync();

    private static async Task<List<(string Url, int Count)>> CountByUrl(IQueryable<CacheRecord> records) =>
        (await records.GroupBy(r => r.Cache.Url).Select(g => new { Url = g.Key, Count = g.Count() }).ToListAsync())
        .Select(x => (x.Url, x.Count))
        .ToList();

    /// <summary>Zero, which no page has, when the number does not fit.</summary>
    private static int Number(Match match, int group) =>
        int.TryParse(match.Groups[group].ValueSpan, out var number) ? number : 0;

    private static Expression<Func<CacheRecord, bool>> Of(string path)
    {
        var plainPath = path + Plain;
        var pathWithQuery = path + "?";
        var plainPathWithQuery = plainPath + "?";

        return record => record.Cache.Url == path
                         || record.Cache.Url == plainPath
                         || record.Cache.Url.StartsWith(pathWithQuery)
                         || record.Cache.Url.StartsWith(plainPathWithQuery);
    }
}
