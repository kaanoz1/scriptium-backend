namespace ScriptiumBackend.Services.ConcreteServices.VerseSearch;

/// <summary>A found verse with the number of all found verses.</summary>
public sealed class VerseHit
{
    public short VerseId { get; init; }

    public int Total { get; init; }
}
