using System.Globalization;

namespace PenaltyApp.Services;

public static class Fmt
{
    public static string Money(decimal v)
        => v.ToString("#,##0.00", CultureInfo.InvariantCulture).Replace(",", "\u00A0").Replace('.', ',');

    public static string Qty(decimal v)
        => v.ToString("#,##0.###", CultureInfo.InvariantCulture).Replace(",", "\u00A0").Replace('.', ',');

    public static string Num(decimal v)
        => v.ToString("0.###", CultureInfo.InvariantCulture).Replace('.', ',');

    public static string Date(DateOnly d) => d.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
}
