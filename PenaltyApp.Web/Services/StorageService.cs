using System.Text.Json;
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
                var data = JsonSerializer.Deserialize<AppData>(json);
                if (data is { Deliveries.Count: > 0 }) return data;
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
}
