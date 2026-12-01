using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.JSInterop;
using PenaltyApp.Models;

namespace PenaltyApp.Services;

/// <summary>Зберігає дані в localStorage браузера.</summary>
public class StorageService(IJSRuntime js)
{
    private const string Key = "penalty-app-v2";

    public async Task<AppData> LoadAsync()
    {
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", Key);
            if (!string.IsNullOrEmpty(json))
            {
                var data = Migrate(JsonNode.Parse(json))?.Deserialize<AppData>();
                if (data is { Deliveries.Count: > 0 })
                {
                    foreach (var d in data.Deliveries)
                    {
                        if (d.Stages.Count == 0) d.Stages.Add(new Stage());
                        if (d.Invoices.Count == 0) d.Invoices.Add(new Part());
                        if (string.IsNullOrWhiteSpace(d.Unit)) d.Unit = "кг";
                        // Старі етапи без ціни: ціна = вартість / кількість (вартість лишається як була).
                        foreach (var st in d.Stages.Where(st => st.Price == 0 && st.Qty > 0 && st.Value > 0))
                        {
                            st.Price = Math.Round(st.Value / st.Qty, 4);
                            st.ValueEdited = st.Value != st.CalcValue;
                        }
                    }
                    return data;
                }
            }
        }
        catch { /* пошкоджені дані — починаємо з чистого аркуша */ }
        return AppData.CreateDefault();
    }

    public async Task SaveAsync(AppData data)
    {
        try { await js.InvokeVoidAsync("localStorage.setItem", Key, JsonSerializer.Serialize(data)); }
        catch { }
    }

    /// <summary>
    /// Старі формати, щоб збережені дані не загубилися:
    /// 1) у поставки одна дата (DueDate, TotalQty, TotalValue, Parts) — стає одним етапом;
    /// 2) накладні всередині етапів (Stages[].Parts) — переносяться в загальний список накладних.
    /// </summary>
    private static JsonNode? Migrate(JsonNode? root)
    {
        if (root?["Deliveries"] is not JsonArray list) return root;
        foreach (var o in list.OfType<JsonObject>())
        {
            if (!o.ContainsKey("Stages"))
            {
                o["Stages"] = new JsonArray(new JsonObject
                {
                    ["DueDate"] = o["DueDate"]?.DeepClone(),
                    ["Qty"] = o["TotalQty"]?.DeepClone() ?? 0,
                    ["Value"] = o["TotalValue"]?.DeepClone() ?? 0,
                    ["Parts"] = o["Parts"]?.DeepClone() ?? new JsonArray(),
                });
            }
            if (!o.ContainsKey("Invoices"))
            {
                var inv = new JsonArray();
                foreach (var st in (o["Stages"] as JsonArray ?? new JsonArray()).OfType<JsonObject>())
                {
                    foreach (var part in (st["Parts"] as JsonArray ?? new JsonArray()))
                        inv.Add(part?.DeepClone());
                    st.Remove("Parts");
                }
                o["Invoices"] = inv;
            }
            foreach (var k in new[] { "DueDate", "TotalQty", "TotalValue", "Parts", "Delivered", "Remaining" }) o.Remove(k);
        }
        return root;
    }
}
