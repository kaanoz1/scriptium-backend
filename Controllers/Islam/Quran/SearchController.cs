using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Pgvector.EntityFrameworkCore;
using ScriptiumBackend.Classes.ResponseClasses.SearchResult;
using ScriptiumBackend.Db;
using ScriptiumBackend.Dto.Derived.Islam.Quranic.VerseTranslation;
using ScriptiumBackend.Services.ServiceInterfaces;
using ScriptiumBackend.Utils.RateLimiting;
using ScriptiumBackend.Utils.Text;

namespace ScriptiumBackend.Controllers.Islam.Quran;

[ApiController, Route("api/islam/quranic")]
public class SearchController(
    ScriptiumDbContext db,
    ILogger<SearchController> logger,
    ICacheService cacheService,
    IEmbeddingService embeddingService)
    : Controller
{
    private const int ResultCount = 20;

    private const string AllowedCharacters = @"^[\p{L}\p{M}\p{N}\s.,;:'’?!()-]+$";

    private const string InvalidCharacters = "Only letters, numbers, and basic punctuation are allowed.";

    private static readonly TimeSpan CacheLifetime = TimeSpan.FromDays(30);

    [HttpGet("context-search"), EnableRateLimiting(RateLimiting.SemanticSearch)]
    public Task<IActionResult> Search(
        [FromQuery, Required, StringLength(100, MinimumLength = 2),
         RegularExpression(AllowedCharacters, ErrorMessage = InvalidCharacters)]
        string query) => Respond(query, SearchMeanings);

    [HttpGet("text-search"), EnableRateLimiting(RateLimiting.Search)]
    public Task<IActionResult> TextSearch(
        [FromQuery, Required, StringLength(100, MinimumLength = 2),
         RegularExpression(AllowedCharacters, ErrorMessage = InvalidCharacters)]
        string query) =>
        Respond(query, async text => ArabicNormalizer.ContainsArabic(text)
            ? await SearchVerseTexts(text)
            : await SearchTranslationTexts(text));

    /// <param name="findIds">Finds verse translations, the best first, or null when the search is unavailable.</param>
    private async Task<IActionResult> Respond(string query, Func<string, Task<List<long>?>> findIds)
    {
        var cacheKey = Request.GetEncodedPathAndQuery();

        try
        {
            if (await cacheService.Get<SearchResult>(cacheKey, CacheLifetime) is { } cached)
                return Ok(new { data = cached.Data });

            var ids = await findIds(query);
            if (ids is null)
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Semantic search is not available.");
            if (ids.Count == 0)
                return Ok(new { data = new SearchResult() });

            var result = new SearchResult(await Load(ids));
            await cacheService.Save(cacheKey, result, CacheLifetime);
            return Ok(new { data = result });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error in search {Path}", cacheKey);
            return StatusCode(500, "Internal server error.");
        }
    }

    /// <summary>The translations with their verses, in the order of the ids.</summary>
    private async Task<List<WithVerse>> Load(List<long> ids)
    {
        var translations = await db.QVerseTranslations
            .AsNoTrackingWithIdentityResolution()
            .AsSplitQuery()
            .Where(vt => ids.Contains(vt.Id))
            .IncludeForSearchResult()
            .ToDictionaryAsync(vt => vt.Id);

        return ids.Where(translations.ContainsKey).Select(id => translations[id].ToWithVerse()).ToList();
    }

    private async Task<List<long>?> SearchMeanings(string query)
    {
        var queryEmbedding = await embeddingService.GenerateEmbeddingAsync(query);
        if (queryEmbedding is null) return null;

        return await db.QVerseTranslations
            .AsNoTracking()
            .Where(vt => vt.Embedding != null)
            .OrderBy(vt => vt.Embedding!.L2Distance(queryEmbedding))
            .Select(vt => vt.Id)
            .Take(ResultCount)
            .ToListAsync();
    }

    private Task<List<long>> SearchTranslationTexts(string query)
    {
        var translations = db.QVerseTranslations.AsNoTracking();

        foreach (var term in query.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            translations = translations.Where(vt => EF.Functions.ILike(vt.Text, $"%{term}%"));

        return translations
            .OrderByDescending(vt => EF.Functions.TrigramsSimilarity(vt.Text, query))
            .Select(vt => vt.Id)
            .Take(ResultCount)
            .ToListAsync();
    }

    /// <summary>Verses whose Arabic text contains every word, each with its first translation.</summary>
    private Task<List<long>> SearchVerseTexts(string query)
    {
        var text = string.Concat(query.Where(c => !ArabicNormalizer.IsDiacritic(c)));
        var verses = db.QVerses.AsNoTracking().Where(v => v.Translations.Any());

        foreach (var term in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            verses = verses.Where(v => EF.Functions.Like(v.SimpleClean, $"%{term}%"));

        return verses
            .OrderBy(v => v.Id)
            .Take(ResultCount)
            .Select(v => v.Translations.OrderBy(t => t.Id).First().Id)
            .ToListAsync();
    }
}
