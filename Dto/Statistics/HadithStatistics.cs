using ScriptiumBackend.Dto.Derived.Islam.Hadith.ArabicOnly;
using ScriptiumBackend.Interfaces;
using ScriptiumBackend.Model.Derived.Islam.Hadith.ArabicOnly.Enums;

namespace ScriptiumBackend.Dto.Statistics;

public class HadithStatistics : ICacheable
{
    public required DateTime GeneratedAt { get; init; }
    public required List<CodeCount> GradeDistribution { get; init; }
    public required List<BookPlain> LargestBooks { get; init; }

    /// <summary>Genres, the one with the most narrations first.</summary>
    public required List<CategorySize> Categories { get; init; }

    public required List<NarratorMentionCount> MostMentionedNarrators { get; init; }

    /// <summary>A quotation of a verse range counts for every verse in it.</summary>
    public required List<VerseCount> MostQuotedVerses { get; init; }

    public required List<QuotingHadith> MostQuotingHadiths { get; init; }
}

public class CategorySize
{
    public required BookCategoryKind Id { get; init; }
    public required string Name { get; init; }
    public required int BookCount { get; init; }
    public required int HadithCount { get; init; }
}

public class NarratorMentionCount
{
    public required NarratorPlain Narrator { get; init; }
    public required int Count { get; init; }
}

public class QuotingHadith
{
    public required BookPlain Book { get; init; }
    public required int Number { get; init; }
    public required int Count { get; init; }
}
