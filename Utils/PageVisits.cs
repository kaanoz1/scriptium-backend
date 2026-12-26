using System.Linq.Expressions;
using ScriptiumBackend.Model.Util;

namespace ScriptiumBackend.Utils;

/// <summary>
/// Tells which fetch records are visits of a page. A part of the URL is not enough:
/// "/verse/2/2" is also a part of "/verse/2/255" and of "/verse/2/2/daily".
/// </summary>
public static class PageVisits
{
    private const string Root = "/api/islam/quranic";
    private const string Plain = "/plain";
    private const string Statistics = "/daily";

    public static Expression<Func<CacheRecord, bool>> OfVerse(int chapter, int verse) =>
        Of($"{Root}/verse/{chapter}/{verse}");

    public static Expression<Func<CacheRecord, bool>> OfChapter(int chapter) =>
        Of($"{Root}/chapter/{chapter}");

    public static Expression<Func<CacheRecord, bool>> OfAnyVerse() =>
        record => record.Cache.Url.StartsWith($"{Root}/verse/") && !record.Cache.Url.EndsWith(Statistics);

    public static Expression<Func<CacheRecord, bool>> OfAnyChapter() =>
        record => record.Cache.Url.StartsWith($"{Root}/chapter/")
                  && !record.Cache.Url.StartsWith($"{Root}/chapter/list")
                  && !record.Cache.Url.EndsWith(Statistics);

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
