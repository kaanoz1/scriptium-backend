namespace ScriptiumBackend.Utils.Text.Numbers;

public sealed class GermanNumbers : AlphabeticNumberLanguage
{
    private static readonly string[] One = ["ein", "eins", "eine", "einen", "einem", "einer", "eines"];

    private static readonly string[] Small =
    [
        "", "ein", "zwei", "drei", "vier", "fünf", "sechs", "sieben", "acht", "neun", "zehn", "elf", "zwölf",
        "dreizehn", "vierzehn", "fünfzehn", "sechzehn", "siebzehn", "achtzehn", "neunzehn",
    ];

    private static readonly string[] Tens =
        ["", "zehn", "zwanzig", "dreißig", "vierzig", "fünfzig", "sechzig", "siebzig", "achtzig", "neunzig"];

    public override string Code => "de";

    public override IEnumerable<string> Parts => [.. Small, .. Tens, "hundert", "tausend"];

    protected override IEnumerable<string> Variants(int number) => number switch
    {
        1 => One,
        < 20 => [Small[number]],
        < 100 when number % 10 == 0 => [Tens[number / 10]],
        < 100 => [$"{Small[number % 10]}und{Tens[number / 10]}"],
        < 1000 => Scaled(number, 100, "hundert"),
        _ => Scaled(number, 1000, "tausend"),
    };

    private IEnumerable<string> Scaled(int number, int scale, string name)
    {
        var heads = number / scale == 1
            ? [name, $"ein{name}"]
            : Variants(number / scale).Select(count => count + name);
        return WithRest(heads, number % scale, "", "und");
    }
}
