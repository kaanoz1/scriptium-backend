namespace ScriptiumBackend.Services.ConcreteServices.VerseSearch;

public sealed record FoundTranslation(
    int VerseId, short Id, string Name, List<string> Authors, string Language, string Text);
