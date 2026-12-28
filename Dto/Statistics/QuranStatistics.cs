using ScriptiumBackend.Dto.Derived.Islam.Quranic.Root;
using ScriptiumBackend.Interfaces;

namespace ScriptiumBackend.Dto.Statistics;

public class QuranStatistics : ICacheable
{
    public required DateTime GeneratedAt { get; init; }

    /// <summary>All chapters in mushaf order.</summary>
    public required List<ChapterLength> Chapters { get; init; }

    public required List<WithWordCount> TopRoots { get; init; }
    public required List<VerseLength> LongestVerses { get; init; }
    public required List<VerseLength> ShortestVerses { get; init; }
    public required List<LanguageCount> TranslationLanguages { get; init; }
}

public class ChapterLength
{
    public required int Sequence { get; init; }
    public required string Name { get; init; }
    public required int VerseCount { get; init; }
    public required int WordCount { get; init; }
}

public class VerseLength
{
    public required int Chapter { get; init; }
    public required int Verse { get; init; }
    public required int WordCount { get; init; }
    public required string Text { get; init; }
}

public class LanguageCount
{
    public required Sealed.Language.Plain Language { get; init; }
    public required int Count { get; init; }
}
