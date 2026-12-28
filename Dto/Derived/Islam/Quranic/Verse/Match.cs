using ScriptiumBackend.Dto.Derived.Islam.Hadith.ArabicOnly;

namespace ScriptiumBackend.Dto.Derived.Islam.Quranic.Verse;

/// <summary>A verse found by a search, with the matching translations: the best one of each language.</summary>
public class Match
{
    public required Chapter.Complete Chapter { get; init; }

    public required int Sequence { get; init; }

    public required string Text { get; init; }

    /// <summary>Found words in <see cref="Text"/>; empty when the search was not in Arabic.</summary>
    public required List<TextRange> Highlights { get; init; }

    public required List<TranslationMatch> Translations { get; init; }
}

public class TranslationMatch
{
    public required string Name { get; init; }

    public required List<string> Authors { get; init; }

    public required string Language { get; init; }

    public required string Text { get; init; }

    public required List<TextRange> Highlights { get; init; }
}
