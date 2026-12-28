using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using ScriptiumBackend.Dto.Statistics;
using ScriptiumBackend.Services.ConcreteServices.Statistics;
using ScriptiumBackend.Services.ServiceInterfaces;

namespace ScriptiumBackend.Controllers;

/// <summary>Library-wide figures and anonymous, aggregate reading activity.</summary>
[ApiController, Route("api/statistics")]
public class LibraryStatisticsController(
    QuranFigures quran,
    HadithFigures hadith,
    UsageFigures usage,
    ILogger<LibraryStatisticsController> logger,
    ICacheService cacheService) : CachedControllerBase(cacheService, logger)
{
    private static readonly TimeSpan FiguresLifetime = TimeSpan.FromDays(1);
    private static readonly TimeSpan UsageLifetime = TimeSpan.FromHours(1);

    [HttpGet("overview")]
    public Task<IActionResult> Overview() => Cached<LibraryOverview>(async () => new LibraryOverview
    {
        GeneratedAt = DateTime.UtcNow,
        Quran = await quran.Totals(),
        Hadith = await hadith.Totals(),
    }, validFor: FiguresLifetime);

    [HttpGet("quran")]
    public Task<IActionResult> Quran() =>
        Cached<QuranStatistics>(async () => await quran.Statistics(), validFor: FiguresLifetime);

    [HttpGet("hadith")]
    public Task<IActionResult> Hadith() =>
        Cached<HadithStatistics>(async () => await hadith.Statistics(), validFor: FiguresLifetime);

    [HttpGet("usage")]
    public Task<IActionResult> Usage() =>
        Cached<UsageStatistics>(async () => await usage.Statistics(), validFor: UsageLifetime);

    [HttpGet("usage/chapter/{chapter:int}")]
    public Task<IActionResult> ChapterUsage([FromRoute, Range(1, 114)] int chapter) =>
        Cached<PageUsage>(async () => await usage.OfChapter(chapter), validFor: UsageLifetime);

    [HttpGet("usage/verse/{chapter:int}/{verse:int}")]
    public Task<IActionResult> VerseUsage([FromRoute, Range(1, 114)] int chapter, [FromRoute, Range(1, 286)] int verse) =>
        Cached(() => usage.OfVerse(chapter, verse), validFor: UsageLifetime);
}
