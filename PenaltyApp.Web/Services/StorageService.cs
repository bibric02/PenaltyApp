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
                        if (d.Stages.Count == 0) d.Stages.Add(Stage.CreateDefault());
                        if (string.IsNullOrWhiteSpace(d.Unit)) d.Unit = "кг";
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
    /// Старий формат: у поставки одна дата (DueDate, TotalQty, TotalValue, Parts).
    /// Переносимо це в один етап, щоб збережені дані не загубилися.
    /// </summary>
    private static JsonNode? Migrate(JsonNode? root)
    {
        if (root?["Deliveries"] is not JsonArray list) return root;
        foreach (var o in list.OfType<JsonObject>())
        {
            if (o.ContainsKey("Stages")) continue;
            o["Stages"] = new JsonArray(new JsonObject
            {
                ["DueDate"] = o["DueDate"]?.DeepClone(),
                ["Qty"] = o["TotalQty"]?.DeepClone() ?? 0,
                ["Value"] = o["TotalValue"]?.DeepClone() ?? 0,
                ["Parts"] = o["Parts"]?.DeepClone() ?? new JsonArray(),
            });
            o.Remove("DueDate"); o.Remove("TotalQty"); o.Remove("TotalValue"); o.Remove("Parts");
        }
        return root;
    }
}
