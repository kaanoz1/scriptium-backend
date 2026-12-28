using ScriptiumBackend.Interfaces;

namespace ScriptiumBackend.Dto.Statistics;

public class LibraryOverview : ICacheable
{
    public required DateTime GeneratedAt { get; init; }
    public required QuranTotals Quran { get; init; }
    public required HadithTotals Hadith { get; init; }
}

public class QuranTotals
{
    public required int Chapters { get; init; }
    public required int Verses { get; init; }
    public required int Words { get; init; }
    public required int Roots { get; init; }
    public required int Translations { get; init; }
    public required int TranslationLanguages { get; init; }
    public required int Authors { get; init; }
    public required int VerseTranslations { get; init; }

    /// <summary>Transliterated chapter names, verses and words.</summary>
    public required int Transliterations { get; init; }
}

public class HadithTotals
{
    public required int Books { get; init; }
    public required int Categories { get; init; }
    public required int Hadiths { get; init; }
    public required int Chains { get; init; }
    public required int Narrators { get; init; }
    public required int Scholars { get; init; }
    public required int Statements { get; init; }
    public required int Topics { get; init; }
    public required int MeaningGroups { get; init; }
    public required int QuranQuotes { get; init; }
}
