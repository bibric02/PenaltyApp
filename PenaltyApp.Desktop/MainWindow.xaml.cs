using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace PenaltyApp.Desktop;

public partial class MainWindow : Window
{
    private const string Host = "penalty.example";

    public MainWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        try
        {
            // Дані (localStorage) зберігаються тут, а не в папці програми.
            var dataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PenaltyApp", "WebView2");
            var env = await CoreWebView2Environment.CreateAsync(null, dataDir);
            await Web.EnsureCoreWebView2Async(env);

            var core = Web.CoreWebView2;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.SetVirtualHostNameToFolderMapping(
                Host, Path.Combine(AppContext.BaseDirectory, "web"), CoreWebView2HostResourceAccessKind.Allow);
            core.WebMessageReceived += OnMessage;
            core.NewWindowRequested += (_, e) => e.Handled = true;

            Web.Source = new Uri($"https://{Host}/index.html");
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Не вдалося запустити вбудований браузер (WebView2 Runtime).\n" +
                "Встановіть його з https://developer.microsoft.com/microsoft-edge/webview2/ і запустіть знову.\n\n" + ex.Message,
                "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }

    private async void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var root = JsonDocument.Parse(e.WebMessageAsJson).RootElement;
            var type = root.GetProperty("type").GetString();
            if (type == "save")
            {
                var bytes = Convert.FromBase64String(root.GetProperty("base64").GetString() ?? "");
                var name = root.GetProperty("name").GetString() ?? "document.docx";
                // .json — файл розрахунку (перенесення/копія), .docx — документ Word.
                var isData = name.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
                var sd = new SaveFileDialog
                {
                    Filter = isData ? "Розрахунок (*.json)|*.json" : "Word (*.docx)|*.docx",
                    FileName = name,
                    DefaultExt = isData ? ".json" : ".docx"
                };
                if (sd.ShowDialog(this) != true) return;
                await File.WriteAllBytesAsync(sd.FileName, bytes);
                if (!isData) Process.Start(new ProcessStartInfo(sd.FileName) { UseShellExecute = true });
                return;
            }
            if (type != "print") return;

            var widthMm = root.GetProperty("widthMm").GetDouble();
            var heightMm = root.GetProperty("heightMm").GetDouble();
            var landscape = root.GetProperty("landscape").GetBoolean();
            var marginMm = root.GetProperty("marginMm").GetDouble();

            var dlg = new SaveFileDialog
            {
                Filter = "PDF (*.pdf)|*.pdf",
                FileName = "penya-shtraf.pdf",
                DefaultExt = ".pdf"
            };
            if (dlg.ShowDialog(this) != true) return;

            var core = Web.CoreWebView2;
            var ps = core.Environment.CreatePrintSettings();
            ps.Orientation = landscape ? CoreWebView2PrintOrientation.Landscape : CoreWebView2PrintOrientation.Portrait;
            ps.PageWidth = widthMm / 25.4;     // дюйми, книжкова орієнтація; поворот задає Orientation
            ps.PageHeight = heightMm / 25.4;
            ps.MarginTop = ps.MarginBottom = ps.MarginLeft = ps.MarginRight = marginMm / 25.4;
            ps.ShouldPrintHeaderAndFooter = false;   // без дати, адреси й номерів сторінок
            ps.ShouldPrintBackgrounds = true;

            var ok = await core.PrintToPdfAsync(dlg.FileName, ps);
            if (ok) Process.Start(new ProcessStartInfo(dlg.FileName) { UseShellExecute = true });
            else MessageBox.Show("Не вдалося зберегти PDF.", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
