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
        foreach (var st in d.Stages.Where(st => st.DueDate is not null && st.Qty > 0).OrderBy(st => st.DueDate))
        {
            foreach (var p in st.Parts.Where(p => p.Date is not null && p.Qty > 0).OrderBy(p => p.Date))
            {
                // Вартість частини пропорційна її кількості в межах етапу.
                var value = st.Value * p.Qty / st.Qty;
                var days = OverdueDays(st.DueDate!.Value, p.Date!.Value);
                var penalty = Round(value * days * s.PenaltyPercent / 100m);
                var over = days > s.FineThresholdDays;
                var fine = over ? Round(value * s.FinePercent / 100m) : 0m;

                rows.Add(new ResultRow(d.Place, st.DueDate.Value, p.Date.Value, p.Qty, Round(value), days,
                    penalty, fine, over, p.Invoice, p.InvoiceDate, d.Unit));
            }
        }
        return rows;
    }

    private static decimal Round(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
}
