using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.JSInterop;
using PenaltyApp.Models;

namespace PenaltyApp.Services;

/// <summary>
/// Дані в localStorage браузера:
/// поточний розрахунок (зберігається автоматично при кожній зміні) і список збережених розрахунків.
/// </summary>
public class StorageService(IJSRuntime js)
{
    private const string Key = "penalty-app-v2";
    private const string SavesKey = "penalty-app-saves";

    public async Task<AppData> LoadAsync()
    {
        try { return FromJson(await js.InvokeAsync<string?>("localStorage.getItem", Key)) ?? AppData.CreateDefault(); }
        catch { return AppData.CreateDefault(); /* пошкоджені дані — починаємо з чистого аркуша */ }
    }

    public async Task<bool> SaveAsync(AppData data)
    {
        try { await js.InvokeVoidAsync("localStorage.setItem", Key, ToJson(data)); return true; }
        catch { return false; }
    }

    // ===== Збережені розрахунки =====

    public async Task<List<SavedCalc>> ListAsync()
    {
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", SavesKey);
            if (string.IsNullOrEmpty(json) || JsonNode.Parse(json) is not JsonArray arr) return new();
            var list = new List<SavedCalc>();
            foreach (var o in arr.OfType<JsonObject>())
            {
                try
                {
                    var data = FromNode(o["Data"]);
                    if (data is null) continue;
                    list.Add(new SavedCalc
                    {
                        Id = o["Id"]?.GetValue<Guid>() ?? Guid.NewGuid(),
                        Name = o["Name"]?.GetValue<string>() ?? "",
                        SavedAt = o["SavedAt"]?.GetValue<DateTime>() ?? default,
                        Data = data,
                    });
                }
                catch { /* один пошкоджений запис не ламає весь список */ }
            }
            return list.OrderByDescending(s => s.SavedAt).ToList();
        }
        catch { return new(); }
    }

    /// <summary>Зберігає копію розрахунку в списку (оновлює запис, якщо він уже є).</summary>
    public async Task<SavedCalc> SaveCopyAsync(AppData data)
    {
        data.SaveId ??= Guid.NewGuid();
        var list = await ListAsync();
        list.RemoveAll(s => s.Id == data.SaveId);
        var item = new SavedCalc { Id = data.SaveId.Value, Name = data.Name, SavedAt = DateTime.Now, Data = Clone(data) };
        list.Insert(0, item);
        await WriteList(list);
        await SaveAsync(data);
        return item;
    }

    public async Task DeleteAsync(Guid id)
    {
        var list = await ListAsync();
        list.RemoveAll(s => s.Id == id);
        await WriteList(list);
    }

    private Task WriteList(List<SavedCalc> list)
        => js.InvokeVoidAsync("localStorage.setItem", SavesKey, JsonSerializer.Serialize(list)).AsTask();

    // ===== JSON =====

    public static string ToJson(AppData data, bool indented = false)
        => JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = indented });

    public static AppData Clone(AppData data) => FromJson(ToJson(data))!;

    /// <summary>Читає розрахунок з JSON (у т.ч. зі старих форматів і з експортованого файлу). null — якщо не вийшло.</summary>
    public static AppData? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return FromNode(JsonNode.Parse(json)); }
        catch { return null; }
    }

    private static AppData? FromNode(JsonNode? node)
    {
        var data = Migrate(node?.DeepClone())?.Deserialize<AppData>();
        if (data is null || data.Deliveries.Count == 0) return null;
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
