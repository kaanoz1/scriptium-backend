namespace ScriptiumBackend.Utils.Text.Numbers;

public sealed class ChineseNumbers : NumberLanguage
{
    private const string Digits = "零一二三四五六七八九";

    private const string Numerals = "零一二三四五六七八九十百千万萬两兩";

    private static readonly (int Scale, string Name)[] Scales = [(1000, "千"), (100, "百"), (10, "十"), (1, "")];

    public override string Code => "zh";

    public override string PatternOf(int number)
    {
        // "一" alone is part of many words.
        var counted = number == 1 ? "(?=[个個位只隻天日年夜])" : "";
        return $"(?<![{Numerals}])(?:{string.Join('|', Spell(number))})(?![{Numerals}]){counted}";
    }

    protected override IEnumerable<string> Variants(int number)
    {
        var text = Write(number);
        string[] shortened = text.StartsWith("一十") ? [text[1..]]
            : number is 100 or 1000 or 10_000 ? [text, text[1..]]
            : [text];
        return shortened
            .SelectMany(t => number is 2
                ? new[] { "二", "两", "兩" }
                : [t, t.Replace("二百", "两百").Replace("二千", "两千")])
            .SelectMany(t => new[] { t, t.Replace('万', '萬').Replace('两', '兩') });
    }

    private static string Write(int number)
    {
        if (number < 10_000) return WriteBelowTenThousand(number);

        var rest = number % 10_000;
        var gap = rest is > 0 and < 1000 ? "零" : "";
        return $"{WriteBelowTenThousand(number / 10_000)}万{gap}{WriteBelowTenThousand(rest)}";
    }

    private static string WriteBelowTenThousand(int number)
    {
        var text = "";
        foreach (var (scale, name) in Scales)
        {
            var digit = number / scale % 10;
            if (digit > 0) text += Digits[digit] + name;
            else if (text != "" && !text.EndsWith('零') && number % scale > 0) text += "零";
        }

        return text;
    }
}
