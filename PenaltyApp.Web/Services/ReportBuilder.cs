using System.Net;
using System.Text;
using PenaltyApp.Models;

namespace PenaltyApp.Services;

/// <summary>Будує початковий HTML документа для редактора перед збереженням у PDF.</summary>
public static class ReportBuilder
{
    public static string Build(AppData data)
    {
        var rows = data.Deliveries.SelectMany(d => Calculator.Build(d, data.Settings)).ToList();
        var fines = rows.Where(r => r.OverThreshold).ToList();
        var sb = new StringBuilder();

        sb.Append("<h2>Розрахунок пені та штрафу</h2>");
        sb.Append("<p data-ph=\"Вступний текст: реквізити, номер договору… (клацніть і пишіть)\"></p>");
        Narrative(sb, data, rows);

sb.Append(
    $"Таким чином, поставку Товару до військових частин __ було здійснено з порушенням строків виконання зобов’язання чим порушено умови вищезазначеного Договору.\n" +
    "Згідно з частиною першою статті 530 Цивільного кодексу України якщо у зобов’язанні встановлено строк (термін) його виконання, то воно підлягає виконанню у цей строк (термін). \n" +
    "Відповідно до частини першої статті 629 Цивільного кодексу України договір є обов’язковим для виконання сторонами. \n" +
    "Згідно з частиною першою статті 610 Цивільного кодексу України порушенням зобов’язань є його невиконання або виконання з порушенням умов, визначених змістом зобов’язання. \n" +
    "Відповідно до умов пункту 8.3. Договору за порушення строків поставки товару, зазначеного у письмовій заявці Замовника, Постачальник сплачує Замовнику пеню у розмірі 0,1 % вартості товару, з яких допущено прострочення виконання за кожний день прострочення. За прострочення поставки понад 30 календарних днів додатково стягується штраф у розмірі 7 % вартості непоставленого товару. У випадку порушення строків поставки понад 30 календарних днів Замовник має право в односторонньому порядку відмовитись повністю або частково від цього Договору. \n" +
    "Разом з цим, за неналежне виконання своїх зобов’язань за Договором Постачальник має сплатити:");

sb.Append("<h3>Пеня за Товар, поставлений з порушенням строків</h3>");
Table(sb, rows, "Сума пені (грн)", r => r.Penalty);
decimal totalPenalty = rows.Sum(r => (decimal)r.Penalty);
sb.Append("<p><b>Загальна сума пені: ").Append(Fmt.Money(totalPenalty)).Append(" грн</b></p>");

sb.Append("<h3>Штраф за поставлений Товар з порушенням строку понад ")
  .Append(data.Settings.FineThresholdDays).Append(" днів</h3>");
Table(sb, fines, "Сума штрафу (грн)", r => r.Fine);
decimal totalFine = fines.Sum(r => (decimal)r.Fine);
sb.Append("<p><b>Загальна сума штрафу: ").Append(Fmt.Money(totalFine)).Append(" грн</b></p>");

// Виправлено додавання (зведено в числові типи, щоб C# не склеював як рядки всередині Append)
decimal totalSanctions = totalPenalty + totalFine;
sb.Append("<p><b>Загальна сума штрафних санкцій: ").Append(Fmt.Money(totalSanctions)).Append(" грн</b></p>");
        sb.Append("<p data-ph=\"Примітки, висновки, підписи… (клацніть і пишіть)\"></p>");
        return sb.ToString();
    }

    /// <summary>Текст перед таблицями: що було визначено в Заявці і що фактично поставлено.</summary>
    private static void Narrative(StringBuilder sb, AppData data, List<ResultRow> rows)
    {
        const string P = "<p style=\"text-align:justify;text-indent:1.25cm\">";
        var plan = data.Deliveries
            .Select(d => (d, stages: d.Stages.Where(st => st.DueDate is not null && st.Qty > 0).OrderBy(st => st.DueDate).ToList()))
            .Where(x => x.stages.Count > 0).ToList();
        if (plan.Count > 0)
        {
            sb.Append(P).Append("У Заявці на поставку Товару за Договором було визначено, що ");
            sb.Append(string.Join("; ", plan.Select(x =>
                "до військової частини " + WebUtility.HtmlEncode(x.d.Place) +
                " Товар поставляється " + (x.stages.Count > 1 ? "частинами: " : "") +
                string.Join(", ", x.stages.Select(st =>
                    "у кількості " + Fmt.Qty(st.Qty) + " " + WebUtility.HtmlEncode(x.d.Unit) +
                    " – до " + Fmt.Date(st.DueDate!.Value))))));
            sb.Append(".</p>");
        }

        // Одна накладна може закривати два етапи (два рядки в таблиці) — у тексті це одна поставка.
        foreach (var g in rows.GroupBy(r => r.InvoiceId))
        {
            var r = g.First();
            var inv = string.IsNullOrWhiteSpace(r.Invoice) ? "____" : WebUtility.HtmlEncode(r.Invoice);
            var invDate = r.InvoiceDate is null ? "____" : Fmt.Date(r.InvoiceDate.Value);
            sb.Append(P).Append("Відповідно до видаткової накладної № ").Append(inv)
              .Append(" від ").Append(invDate)
              .Append(" Постачальником ").Append(g.Any(x => x.Days > 0) ? "лише " : "").Append(Fmt.Date(r.Actual))
              .Append(" здійснено поставку Товару у кількості ").Append(Fmt.Qty(g.Sum(x => x.Qty)))
              .Append(" ").Append(WebUtility.HtmlEncode(r.Unit)).Append(" на суму ").Append(Fmt.Money(g.Sum(x => x.Value)))
              .Append(" грн до військової частини ").Append(WebUtility.HtmlEncode(r.Place)).Append(".</p>");
        }
    }

    private static void Table(StringBuilder sb, List<ResultRow> rows, string lastHeader, Func<ResultRow, decimal> last)
    {
        var units = rows.Select(r => r.Unit).Distinct().ToList();
        var common = units.Count == 1 ? units[0] : null;
        sb.Append("<table><thead><tr><th>Місце поставки</th><th>Дата поставки відповідно заявки</th>")
          .Append("<th>Дата поставки Товару (фактично)</th><th>Кількість Товару")
          .Append(common is null ? "" : " (" + WebUtility.HtmlEncode(common) + ")").Append("</th>")
          .Append("<th>Вартість поставленого Товару (грн)</th><th>Кількість днів прострочення</th><th>")
          .Append(lastHeader).Append("</th></tr></thead><tbody>");
        foreach (var r in rows)
        {
            sb.Append("<tr><td>").Append(WebUtility.HtmlEncode(r.Place)).Append("</td><td>")
              .Append(Fmt.Date(r.Due)).Append("</td><td>").Append(Fmt.Date(r.Actual)).Append("</td><td>")
              .Append(Fmt.Qty(r.Qty)).Append(common is null ? " " + WebUtility.HtmlEncode(r.Unit) : "").Append("</td><td>").Append(Fmt.Money(r.Value)).Append("</td><td>")
              .Append(r.Days).Append("</td><td>").Append(Fmt.Money(last(r))).Append("</td></tr>");
        }
        if (rows.Count == 0) sb.Append("<tr><td colspan=\"7\">—</td></tr>");
        sb.Append("</tbody></table>");
    }
}
