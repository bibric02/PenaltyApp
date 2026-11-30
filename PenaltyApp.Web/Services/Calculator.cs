using PenaltyApp.Models;

namespace PenaltyApp.Services;

public static class Calculator
{
    /// <summary>
    /// Дні прострочення БЕЗ урахування дати за заявкою та фактичної дати:
    /// 12.09 -> 14.09 = 1 день; 12.09 -> 13.09 = 0 днів.
    /// </summary>
    public static int OverdueDays(DateOnly due, DateOnly actual)
        => Math.Max(0, actual.DayNumber - due.DayNumber - 1);

    public static List<ResultRow> Build(Delivery d, Settings s)
    {
        var rows = new List<ResultRow>();
        if (d.DueDate is null || d.TotalQty <= 0) return rows;

        foreach (var p in d.Parts.Where(p => p.Date is not null && p.Qty > 0).OrderBy(p => p.Date))
        {
            // Вартість частини пропорційна її кількості.
            var value = d.TotalValue * p.Qty / d.TotalQty;
            var days = OverdueDays(d.DueDate.Value, p.Date!.Value);
            var penalty = Round(value * days * s.PenaltyPercent / 100m);
            var over = days > s.FineThresholdDays;
            var fine = over ? Round(value * s.FinePercent / 100m) : 0m;

            rows.Add(new ResultRow(d.Place, d.DueDate.Value, p.Date.Value, p.Qty, Round(value), days, penalty, fine, over, p.Invoice, p.InvoiceDate));
        }
        return rows;
    }

    private static decimal Round(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
}
