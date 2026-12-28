namespace ScriptiumBackend.Utils.Text.Numbers;

public sealed class EnglishNumbers : AlphabeticNumberLanguage
{
    private static readonly string[] Small =
    [
        "", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve",
        "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen",
    ];

    private static readonly string[] Tens =
        ["", "ten", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety"];

    public override string Code => "en";

    public override IEnumerable<string> Parts => [.. Small, .. Tens, "hundred", "thousand"];

    protected override IEnumerable<string> Variants(int number) => number switch
    {
        < 20 => [Small[number]],
        < 100 => [Join(Tens[number / 10], Small[number % 10])],
        < 1000 => Scaled(number, 100, "hundred"),
        _ => Scaled(number, 1000, "thousand"),
    };

    private IEnumerable<string> Scaled(int number, int scale, string name)
    {
        var heads = number / scale == 1
            ? [name, $"a {name}", $"one {name}"]
            : Variants(number / scale).Select(count => $"{count} {name}");
        return WithRest(heads, number % scale, " ", " and ");
    }
}
