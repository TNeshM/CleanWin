using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CleanWin.Models;

namespace CleanWin.Core;

public static class BloatwareEngine
{
    public static IReadOnlyList<BloatAppItem> CreateCatalog() =>
    [
        new() { PackageNamePattern = "Clipchamp.Clipchamp", DisplayName = "Clipchamp", Description = "Видеоредактор Microsoft с облачными промо-функциями" },
        new() { PackageNamePattern = "Microsoft.BingNews", DisplayName = "Microsoft News (MSN)", Description = "Новости и рекламные ленты Bing/MSN" },
        new() { PackageNamePattern = "Microsoft.BingWeather", DisplayName = "Погода Bing", Description = "Виджет и приложение погоды MSN с рекламой" },
        new() { PackageNamePattern = "Microsoft.BingFinance", DisplayName = "Финансы Bing", Description = "Финансовый агрегатор MSN" },
        new() { PackageNamePattern = "Microsoft.BingSports", DisplayName = "Спорт Bing", Description = "Спортивные новости MSN" },
        new() { PackageNamePattern = "Microsoft.BingSearch", DisplayName = "Веб-поиск Bing", Description = "Пакет интеграции Bing-поиска в оболочку Windows" },
        new() { PackageNamePattern = "Microsoft.MicrosoftSolitaireCollection", DisplayName = "Microsoft Solitaire Collection", Description = "Пасьянсы с встроенной рекламой" },
        new() { PackageNamePattern = "Microsoft.549981C3F5F10", DisplayName = "Cortana", Description = "Устаревший голосовой ассистент Microsoft" },
        new() { PackageNamePattern = "Microsoft.WindowsFeedbackHub", DisplayName = "Центр отзывов (Feedback Hub)", Description = "Сбор отзывов и диагностических отчётов" },
        new() { PackageNamePattern = "Microsoft.GetHelp", DisplayName = "Техническая поддержка (Get Help)", Description = "Справочный центр Microsoft" },
        new() { PackageNamePattern = "Microsoft.Getstarted", DisplayName = "Советы (Tips / Get Started)", Description = "Подсказки и обучение по Windows" },
        new() { PackageNamePattern = "Microsoft.MicrosoftOfficeHub", DisplayName = "Microsoft 365 (Office Hub)", Description = "Промо-лаунчер подписки Microsoft 365" },
        new() { PackageNamePattern = "Microsoft.People", DisplayName = "Люди (People)", Description = "Устаревшая адресная книга" },
        new() { PackageNamePattern = "Microsoft.PowerAutomateDesktop", DisplayName = "Power Automate Desktop", Description = "Инструмент автоматизации Microsoft" },
        new() { PackageNamePattern = "Microsoft.SkypeApp", DisplayName = "Skype", Description = "Предустановленный клиент Skype" },
        new() { PackageNamePattern = "Microsoft.Todos", DisplayName = "Microsoft To Do", Description = "Облачный список задач Microsoft" },
        new() { PackageNamePattern = "Microsoft.YourPhone", DisplayName = "Связь с телефоном (Phone Link)", Description = "Фоновая синхронизация со смартфоном" },
        new() { PackageNamePattern = "Microsoft.ZuneMusic", DisplayName = "Медиаплеер (Groove / Media Player)", Description = "Стандартный плеер с фоновыми службами" },
        new() { PackageNamePattern = "Microsoft.ZuneVideo", DisplayName = "Кино и ТВ (Movies & TV)", Description = "Магазин и плеер видео Microsoft" },
        new() { PackageNamePattern = "Microsoft.Windows.DevHome", DisplayName = "Dev Home", Description = "Панель разработчика, предустанавливаемая в Win 11" },
        new() { PackageNamePattern = "Microsoft.OutlookForWindows", DisplayName = "Новый Outlook для Windows", Description = "Веб-обёртка Outlook с рекламной лентой" },
        new() { PackageNamePattern = "MicrosoftCorporationII.MicrosoftFamily", DisplayName = "Семейная безопасность (Family)", Description = "Фоновый компонент родительского контроля" },
        new() { PackageNamePattern = "MicrosoftCorporationII.QuickAssist", DisplayName = "Быстрая помощь (Quick Assist)", Description = "Удалённый помощник Microsoft" },
        new() { PackageNamePattern = "Microsoft.XboxGamingOverlay", DisplayName = "Xbox Game Bar", Description = "Игровой оверлей и фоновая запись (если не нужен Xbox)" },
        new() { PackageNamePattern = "Microsoft.GamingApp", DisplayName = "Приложение Xbox", Description = "Клиент Xbox и фоновые игровые промо" }
    ];

    public static async Task<List<BloatAppItem>> ScanInstalledAsync()
    {
        var catalog = CreateCatalog().ToList();

        const string script = "Get-AppxPackage | Select-Object Name, PackageFullName | ForEach-Object { \"$($_.Name)|$($_.PackageFullName)\" }";
        var (exitCode, output, _) = await RunPowerShellAsync(script).ConfigureAwait(false);
        if (exitCode != 0 || string.IsNullOrWhiteSpace(output))
            return catalog;

        var installedMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in output.Replace("\r\n", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var sep = line.IndexOf('|');
            if (sep <= 0) continue;
            var name = line[..sep].Trim();
            var full = line[(sep + 1)..].Trim();
            if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(full))
                installedMap[name] = full;
        }

        foreach (var item in catalog)
        {
            if (installedMap.TryGetValue(item.PackageNamePattern, out var fullName))
                item.InstalledFullName = fullName;
        }

        return catalog;
    }

    public static async Task<(bool Success, string Message)> RemovePackageAsync(BloatAppItem item)
    {
        if (string.IsNullOrWhiteSpace(item.InstalledFullName))
            return (true, "Пакет уже отсутствует.");

        var safeFullName = item.InstalledFullName.Replace("'", "''");
        var safePattern = item.PackageNamePattern.Replace("'", "''");
        var script =
            $"Remove-AppxPackage -Package '{safeFullName}' -ErrorAction Stop; " +
            $"Get-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue | Where-Object {{ $_.DisplayName -eq '{safePattern}' }} | Remove-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue | Out-Null";

        var (exitCode, _, err) = await RunPowerShellAsync(script).ConfigureAwait(false);
        if (exitCode == 0)
        {
            item.InstalledFullName = null;
            return (true, $"Удалено: {item.DisplayName}");
        }

        return (false, $"Не удалось удалить {item.DisplayName}: {err.Trim()}");
    }

    private static async Task<(int ExitCode, string StdOut, string StdErr)> RunPowerShellAsync(string command)
    {
        var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(command));
        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using var proc = Process.Start(psi)
            ?? throw new InvalidOperationException("Не удалось запустить powershell.exe");

        var outTask = proc.StandardOutput.ReadToEndAsync();
        var errTask = proc.StandardError.ReadToEndAsync();
        await proc.WaitForExitAsync().ConfigureAwait(false);
        return (proc.ExitCode, await outTask.ConfigureAwait(false), await errTask.ConfigureAwait(false));
    }
}
