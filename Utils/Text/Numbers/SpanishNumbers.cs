namespace ScriptiumBackend.Utils.Text.Numbers;

public sealed class SpanishNumbers : AlphabeticNumberLanguage
{
    private static readonly string[] Small =
    [
        "", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve", "diez", "once", "doce",
        "trece", "catorce", "quince", "dieciséis", "diecisiete", "dieciocho", "diecinueve", "veinte", "veintiuno",
        "veintidós", "veintitrés", "veinticuatro", "veinticinco", "veintiséis", "veintisiete", "veintiocho",
        "veintinueve",
    ];

    private static readonly string[] Tens =
        ["", "diez", "veinte", "treinta", "cuarenta", "cincuenta", "sesenta", "setenta", "ochenta", "noventa"];

    private static readonly string[] Hundreds =
    [
        "", "ciento", "doscientos", "trescientos", "cuatrocientos", "quinientos", "seiscientos", "setecientos",
        "ochocientos", "novecientos",
    ];

    public override string Code => "es";

    public override IEnumerable<string> Parts => [.. Small, .. Tens, .. Hundreds, "cien", "mil"];

    protected override IEnumerable<string> Variants(int number) => number switch
    {
        1 => ["uno", "una", "un"],
        < 30 => [Small[number]],
        < 100 when number % 10 == 0 => [Tens[number / 10]],
        < 100 => [$"{Tens[number / 10]} y {Small[number % 10]}"],
        100 => ["cien", "ciento"],
        < 1000 => WithRest(HundredsOf(number / 100), number % 100, " "),
        _ => WithRest(ThousandsOf(number / 1000), number % 1000, " "),
    };

    /// <summary>"doscientos" is "doscientas" before a feminine word.</summary>
    private static string[] HundredsOf(int count) =>
        count == 1 ? [Hundreds[1]] : [Hundreds[count], Hundreds[count][..^2] + "as"];

    private IEnumerable<string> ThousandsOf(int count) =>
        count == 1 ? ["mil"] : Variants(count).Select(text => $"{text} mil");
}
