using ScriptiumBackend.Classes.ResponseClasses.Statistics;
using ScriptiumBackend.Interfaces;

namespace ScriptiumBackend.Dto.Statistics;

/// <summary>How often pages were served. Counts requests, not people.</summary>
public class UsageStatistics : ICacheable
{
    public required DateTime GeneratedAt { get; init; }
    public required int TotalFetches { get; init; }

    /// <summary>Pages that were served at least once.</summary>
    public required int TrackedPages { get; init; }

    public required int WindowTotal { get; init; }

    /// <summary>One entry per UTC day of the window, oldest first; days without visits are zero.</summary>
    public required List<DayRecord> Daily { get; init; }

    public required List<VerseCount> TopVerses { get; init; }
    public required List<ChapterCount> TopChapters { get; init; }
}

/// <summary>How often a single page was served.</summary>
public class PageUsage : ICacheable
{
    public required DateTime GeneratedAt { get; init; }

    /// <summary>All visits, also those before the days in <see cref="Daily"/>.</summary>
    public required int Total { get; init; }

    /// <summary>UTC days of the last year with visits, oldest first; days without visits are left out.</summary>
    public required List<DayRecord> Daily { get; init; }
}

public class VerseCount
{
    public required int Chapter { get; init; }
    public required int Verse { get; init; }
    public required int Count { get; init; }
}

public class ChapterCount
{
    public required int Chapter { get; init; }
    public required int Count { get; init; }
}
