using System;
using System.Linq;
using System.Text.Json;
using System.Windows;
using CleanWin.Core;
using CleanWin.Models;
using CleanWin.UI;

namespace CleanWin;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Any(a => string.Equals(a, "--check", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var defs = TweakCatalog.GetAll();
                var scan = await TweakExecutor.ScanAllAsync(defs);
                var summary = new
                {
                    Total = defs.Count,
                    Disabled = scan.Values.Count(v => v.Status == TweakStatus.Disabled),
                    Active = scan.Values.Count(v => v.Status == TweakStatus.Active),
                    Partial = scan.Values.Count(v => v.Status == TweakStatus.Partial),
                    NotPresent = scan.Values.Count(v => v.Status == TweakStatus.NotPresent),
                    Unknown = scan.Values.Count(v => v.Status == TweakStatus.Unknown),
                    IsAdmin = AdminHelper.IsAdministrator()
                };
                Console.WriteLine(JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true }));
                Shutdown(0);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.ToString());
                Shutdown(1);
            }
            return;
        }

        bool startInTray = e.Args.Any(a => string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase));
        var window = new MainWindow(startInTray);
        MainWindow = window;
        if (!startInTray)
            window.Show();
    }
}
