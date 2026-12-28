namespace ScriptiumBackend.Utils.Text.Numbers;

public sealed class TurkishNumbers : AlphabeticNumberLanguage
{
    private static readonly string[] Units =
        ["", "bir", "iki", "üç", "dört", "beş", "altı", "yedi", "sekiz", "dokuz"];

    private static readonly string[] Tens =
        ["", "on", "yirmi", "otuz", "kırk", "elli", "altmış", "yetmiş", "seksen", "doksan"];

    public override string Code => "tr";

    public override IEnumerable<string> Parts => [.. Units, .. Tens, "yüz", "bin"];

    /// <summary>"on dokuzu", "on ikinci". Shorter numbers with a suffix are often other words.</summary>
    protected override bool TakesSuffixes(int number) => number > 10 && number % 10 != 0;

    protected override IEnumerable<string> Variants(int number) => [Write(number)];

    private static string Write(int number) => number switch
    {
        < 100 => Join(Tens[number / 10], Units[number % 10]),
        < 1000 => Join(number < 200 ? "yüz" : $"{Units[number / 100]} yüz", Write(number % 100)),
        _ => Join(number < 2000 ? "bin" : $"{Write(number / 1000)} bin", Write(number % 1000)),
    };
}
