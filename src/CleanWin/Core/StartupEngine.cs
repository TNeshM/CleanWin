using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CleanWin.Models;
using Microsoft.Win32;

namespace CleanWin.Core;

public static class StartupEngine
{
    private const string RunSubKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunWow64SubKey = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovedRunSubKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string ApprovedRun32SubKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32";
    private const string ApprovedFolderSubKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";

    private static readonly HashSet<string> CriticalNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "SecurityHealth",
        "WindowsDefender",
        "RtkAudUService",
        "Realtek HD Audio Universal Service"
    };

    private static readonly string[] ElectronOrBackgroundHints =
    [
        "claude", "discord", "telegram", "slack", "spotify", "steam", "epicgames",
        "vscode", "teams", "zoom", "skype", "viber", "whatsapp", "notion", "obsidian"
    ];

    public static Task<List<StartupItem>> ScanAllAsync()
    {
        return Task.Run(() =>
        {
            var items = new List<StartupItem>();

            ScanRegistryRun(items, RegistryHive.CurrentUser, RunSubKey, ApprovedRunSubKey, StartupSource.RegistryHkcu, "Автозапуск (текущий пользователь)", requiresAdmin: false);
            ScanRegistryRun(items, RegistryHive.LocalMachine, RunSubKey, ApprovedRunSubKey, StartupSource.RegistryHklm, "Автозапуск (вся система HKLM)", requiresAdmin: true);
            ScanRegistryRun(items, RegistryHive.LocalMachine, RunWow64SubKey, ApprovedRun32SubKey, StartupSource.RegistryHklmWow64, "Автозапуск (HKLM 32-bit)", requiresAdmin: true);

            ScanStartupFolder(
                items,
                Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                RegistryHive.CurrentUser,
                StartupSource.StartupFolderUser,
                "Папка «Автозагрузка» (пользователь)",
                requiresAdmin: false);

            ScanStartupFolder(
                items,
                Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup),
                RegistryHive.LocalMachine,
                StartupSource.StartupFolderCommon,
                "Папка «Автозагрузка» (общая)",
                requiresAdmin: true);

            ScanThirdPartyTasks(items);

            return items
                .OrderByDescending(i => i.IsEnabled)
                .ThenBy(i => i.IsSystemCritical)
                .ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        });
    }

    public static void SetEnabled(StartupItem item, bool enabled)
    {
        if (item.IsSystemCritical)
            throw new InvalidOperationException($"Системный элемент «{item.Name}» защищён от отключения.");

        if (item.Source == StartupSource.ScheduledTask)
        {
            if (string.IsNullOrEmpty(item.TaskFolder) || string.IsNullOrEmpty(item.TaskName))
                throw new InvalidOperationException("Не указан путь задачи планировщика.");

            TaskSchedulerEngine.SetTaskEnabled(item.TaskFolder, item.TaskName, enabled);
            item.IsEnabled = enabled;
            return;
        }

        var (hive, approvedSubKey) = item.Source switch
        {
            StartupSource.RegistryHkcu => (RegistryHive.CurrentUser, ApprovedRunSubKey),
            StartupSource.RegistryHklm => (RegistryHive.LocalMachine, ApprovedRunSubKey),
            StartupSource.RegistryHklmWow64 => (RegistryHive.LocalMachine, ApprovedRun32SubKey),
            StartupSource.StartupFolderUser => (RegistryHive.CurrentUser, ApprovedFolderSubKey),
            StartupSource.StartupFolderCommon => (RegistryHive.LocalMachine, ApprovedFolderSubKey),
            _ => throw new NotSupportedException()
        };

        var valueName = item.RegistryValueName ?? item.Name;
        var payload = new byte[12];
        payload[0] = enabled ? (byte)0x02 : (byte)0x03;

        using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
        using var key = baseKey.CreateSubKey(approvedSubKey, writable: true)
            ?? throw new InvalidOperationException($"Не удалось открыть ключ {hive}\\{approvedSubKey}");
        key.SetValue(valueName, payload, RegistryValueKind.Binary);
        item.IsEnabled = enabled;
    }

    private static void ScanRegistryRun(
        List<StartupItem> items,
        RegistryHive hive,
        string runSubKey,
        string approvedSubKey,
        StartupSource source,
        string sourceLabel,
        bool requiresAdmin)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var runKey = baseKey.OpenSubKey(runSubKey, writable: false);
            if (runKey is null) return;

            using var approvedKey = baseKey.OpenSubKey(approvedSubKey, writable: false);

            foreach (var valueName in runKey.GetValueNames())
            {
                if (string.IsNullOrWhiteSpace(valueName)) continue;
                var cmd = Convert.ToString(runKey.GetValue(valueName)) ?? string.Empty;
                var exe = ExtractExecutablePath(cmd);
                bool enabled = DecodeStartupApproved(approvedKey?.GetValue(valueName));

                var exePath = ExtractExecutablePath(cmd);
                items.Add(new StartupItem
                {
                    Id = $"{source}:{valueName}",
                    Name = valueName,
                    Source = source,
                    SourceLabel = sourceLabel,
                    Command = cmd,
                    ExecutablePath = exePath,
                    IsEnabled = enabled,
                    IsSystemCritical = CriticalNames.Contains(valueName),
                    RequiresAdmin = requiresAdmin,
                    Hint = BuildHint(valueName, cmd),
                    RegistryValueName = valueName,
                    Signature = !string.IsNullOrEmpty(exePath) ? SignatureEngine.VerifyFile(exePath) : new SignatureInfo(SignatureStatus.Unknown, string.Empty, string.Empty)
                });
            }
        }
        catch
        {
            // Ignore inaccessible hive/key
        }
    }

    private static void ScanStartupFolder(
        List<StartupItem> items,
        string folderPath,
        RegistryHive approvedHive,
        StartupSource source,
        string sourceLabel,
        bool requiresAdmin)
    {
        if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
            return;

        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(approvedHive, RegistryView.Registry64);
            using var approvedKey = baseKey.OpenSubKey(ApprovedFolderSubKey, writable: false);

            foreach (var file in Directory.GetFiles(folderPath))
            {
                var ext = Path.GetExtension(file);
                if (!ext.Equals(".lnk", StringComparison.OrdinalIgnoreCase) &&
                    !ext.Equals(".exe", StringComparison.OrdinalIgnoreCase) &&
                    !ext.Equals(".bat", StringComparison.OrdinalIgnoreCase) &&
                    !ext.Equals(".cmd", StringComparison.OrdinalIgnoreCase) &&
                    !ext.Equals(".vbs", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var fileName = Path.GetFileName(file);
                var displayName = Path.GetFileNameWithoutExtension(file);
                bool enabled = DecodeStartupApproved(approvedKey?.GetValue(fileName));

                var exePath = ext.Equals(".exe", StringComparison.OrdinalIgnoreCase) ? file : null;
                items.Add(new StartupItem
                {
                    Id = $"{source}:{fileName}",
                    Name = displayName,
                    Source = source,
                    SourceLabel = sourceLabel,
                    Command = file,
                    ExecutablePath = exePath,
                    IsEnabled = enabled,
                    IsSystemCritical = CriticalNames.Contains(displayName),
                    RequiresAdmin = requiresAdmin,
                    Hint = BuildHint(displayName, file),
                    RegistryValueName = fileName,
                    Signature = !string.IsNullOrEmpty(exePath) ? SignatureEngine.VerifyFile(exePath) : new SignatureInfo(SignatureStatus.Unknown, string.Empty, string.Empty)
                });
            }
        }
        catch
        {
            // Ignore inaccessible folder
        }
    }

    private static void ScanThirdPartyTasks(List<StartupItem> items)
    {
        try
        {
            var comType = Type.GetTypeFromProgID("Schedule.Service");
            if (comType is null) return;

            dynamic service = Activator.CreateInstance(comType)!;
            service.Connect();
            dynamic root = service.GetFolder(@"\");
            TraverseTaskFolder(root, @"\", items);
        }
        catch
        {
            // Ignore if Task Scheduler COM fails
        }
    }

    private static void TraverseTaskFolder(dynamic folder, string folderPath, List<StartupItem> items)
    {
        // Skip core Windows OS tasks (already covered by TweakCatalog)
        if (folderPath.StartsWith(@"\Microsoft\Windows", StringComparison.OrdinalIgnoreCase))
            return;

        try
        {
            dynamic tasks = folder.GetTasks(0);
            foreach (dynamic task in tasks)
            {
                try
                {
                    string name = (string)task.Name;
                    bool enabled = (bool)task.Enabled;
                    string xml = string.Empty;
                    try { xml = (string)task.Xml; } catch { }

                    // Skip built-in Microsoft tasks except Edge/OneDrive updaters
                    bool isMicrosoftCore = folderPath.StartsWith(@"\Microsoft", StringComparison.OrdinalIgnoreCase) &&
                                           !name.Contains("Edge", StringComparison.OrdinalIgnoreCase) &&
                                           !name.Contains("OneDrive", StringComparison.OrdinalIgnoreCase);
                    if (isMicrosoftCore)
                        continue;

                    var taskCmd = ExtractExecFromTaskXml(xml) ?? $"{folderPath}\\{name}";
                    var taskExe = ExtractExecutablePath(taskCmd);
                    items.Add(new StartupItem
                    {
                        Id = $"task:{folderPath}\\{name}",
                        Name = name,
                        Source = StartupSource.ScheduledTask,
                        SourceLabel = $"Планировщик ({folderPath})",
                        Command = taskCmd,
                        ExecutablePath = taskExe,
                        IsEnabled = enabled,
                        IsSystemCritical = false,
                        RequiresAdmin = true,
                        Hint = BuildHint(name, xml),
                        TaskFolder = folderPath,
                        TaskName = name,
                        Signature = !string.IsNullOrEmpty(taskExe) ? SignatureEngine.VerifyFile(taskExe) : new SignatureInfo(SignatureStatus.Unknown, string.Empty, string.Empty)
                    });
                }
                catch
                {
                    // Skip unreadable task
                }
            }
        }
        catch
        {
            // Skip inaccessible task list
        }

        try
        {
            dynamic subFolders = folder.GetFolders(0);
            foreach (dynamic sub in subFolders)
            {
                string subPath = (string)sub.Path;
                TraverseTaskFolder(sub, subPath, items);
            }
        }
        catch
        {
            // Skip inaccessible subfolders
        }
    }

    private static bool DecodeStartupApproved(object? raw)
    {
        if (raw is byte[] bytes && bytes.Length >= 1)
            return (bytes[0] & 0x01) == 0; // Odd low bit (0x03, 0x01, etc.) = Disabled in Windows Task Manager
        return true;
    }

    private static string? ExtractExecutablePath(string command)
    {
        if (string.IsNullOrWhiteSpace(command)) return null;
        var trimmed = command.Trim();
        if (trimmed.StartsWith('"'))
        {
            int endQuote = trimmed.IndexOf('"', 1);
            if (endQuote > 1) return trimmed[1..endQuote];
        }

        int exeIdx = trimmed.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (exeIdx > 0)
            return trimmed[..(exeIdx + 4)];

        return null;
    }

    private static string? ExtractExecFromTaskXml(string xml)
    {
        if (string.IsNullOrEmpty(xml)) return null;
        const string openTag = "<Command>";
        const string closeTag = "</Command>";
        int i = xml.IndexOf(openTag, StringComparison.OrdinalIgnoreCase);
        if (i < 0) return null;
        int j = xml.IndexOf(closeTag, i + openTag.Length, StringComparison.OrdinalIgnoreCase);
        if (j < 0) return null;
        return xml[(i + openTag.Length)..j].Trim();
    }

    private static string BuildHint(string name, string commandOrXml)
    {
        var combined = $"{name} {commandOrXml}".ToLowerInvariant();
        if (CriticalNames.Contains(name))
            return "Системная защита Windows — не отключать.";
        if (combined.Contains("telemetry") || combined.Contains("diag") || combined.Contains("crash") || combined.Contains("reporter"))
            return "Агент телеметрии / отчётов о сбоях.";
        if (combined.Contains("update") || combined.Contains("updater") || combined.Contains("helper"))
            return "Фоновый апдейтер — часто висит в системе ради проверки обновлений.";
        if (combined.Contains("onedrive") || combined.Contains("dropbox") || combined.Contains("yandexdisk") || combined.Contains("googledrive"))
            return "Облачная синхронизация в фоне.";
        if (ElectronOrBackgroundHints.Any(k => combined.Contains(k)))
            return "Десктопное приложение (Electron/клиент), запускается само при старте ПК и держит сеть/ОЗУ.";
        return "Сторонний элемент автозапуска.";
    }
}
