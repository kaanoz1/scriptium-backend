using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ScriptiumBackend.Dto.Derived.Islam.Hadith.ArabicOnly;
using ScriptiumBackend.Services.ConcreteServices.VerseSearch;
using ScriptiumBackend.Services.ServiceInterfaces;
using ScriptiumBackend.Utils.RateLimiting;
using VerseMatch = ScriptiumBackend.Dto.Derived.Islam.Quranic.Verse.Match;

namespace ScriptiumBackend.Controllers.Islam.Quran;

[ApiController, Route("api/islam/quranic")]
public class VerseSearchController(
    VerseSearchService verseSearch,
    ILogger<VerseSearchController> logger,
    ICacheService cacheService) : CachedControllerBase(cacheService, logger)
{
    private const int MaxPageSize = 50;

    private const int MaxPage = 1000;

    /// <param name="query">
    /// Words and numbers that must all occur. Accents of Latin letters and Arabic diacritics are ignored.
    /// </param>
    /// <param name="locale">Verses found in a translation of this language come first.</param>
    [HttpGet("verse-search"), EnableRateLimiting(RateLimiting.Search)]
    public Task<IActionResult> Search(
        [FromQuery, Required, StringLength(100, MinimumLength = 1)] string query,
        [FromQuery, StringLength(10)] string locale = "en",
        [FromQuery, Range(1, MaxPage)] int page = 1,
        [FromQuery, Range(1, MaxPageSize)] int pageSize = 20) =>
        Uncached<Paged<VerseMatch>>(async () =>
            await verseSearch.Search(VerseQuery.Parse(query, locale), page, pageSize));
}
