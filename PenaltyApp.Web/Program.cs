using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;
using PenaltyApp;
using PenaltyApp.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddScoped<StorageService>();

var host = builder.Build();

// Мова інтерфейсу, обрана раніше (за замовчуванням — українська).
try
{
    var js = host.Services.GetRequiredService<IJSRuntime>();
    L.Lang = L.Normalize(await js.InvokeAsync<string?>("localStorage.getItem", L.StorageKey));
    await js.InvokeVoidAsync("appFiles.setLang", L.Lang);
}
catch { L.Lang = "uk"; }

await host.RunAsync();
