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

    /// <summary>
    /// Накладні (за датою) по черзі закривають етапи (за датою за заявкою): спочатку найраніший етап.
    /// Якщо накладна закриває кінець одного етапу і початок наступного, вона ділиться на два рядки,
    /// кожен зі своєю датою за заявкою. Кількість понад усі етапи не враховується.
    /// </summary>
    public static List<ResultRow> Build(Delivery d, Settings s)
    {
        var rows = new List<ResultRow>();
        var stages = d.Stages.Where(st => st.DueDate is not null && st.Qty > 0).OrderBy(st => st.DueDate).ToList();
        var left = stages.Select(st => st.Qty).ToArray();
        var i = 0;

        foreach (var p in d.Invoices.Where(p => p.Date is not null && p.Qty > 0).OrderBy(p => p.Date))
        {
            var q = p.Qty;
            while (q > 0 && i < stages.Count)
            {
                var st = stages[i];
                var take = Math.Min(q, left[i]);
                var value = st.Value * take / st.Qty;
                var days = OverdueDays(st.DueDate!.Value, p.Date!.Value);
                var penalty = Round(value * days * s.PenaltyPercent / 100m);
                var over = days > s.FineThresholdDays;
                var fine = over ? Round(value * s.FinePercent / 100m) : 0m;

                rows.Add(new ResultRow(d.Place, st.DueDate.Value, p.Date.Value, take, Round(value), days,
                    penalty, fine, over, p.Invoice, p.InvoiceDate, d.Unit, p.Id));

                q -= take;
                left[i] -= take;
                if (left[i] <= 0) i++;
            }
        }
        return rows;
    }

    private static decimal Round(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
}
