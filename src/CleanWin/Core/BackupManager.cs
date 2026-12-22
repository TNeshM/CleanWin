using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CleanWin.Models;

namespace CleanWin.Core;

public static class BackupManager
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true
    };

    public static string DefaultBackupDirectory =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CleanWin",
            "backups");

    public static BackupSnapshot CaptureSnapshot(
        IEnumerable<TweakDefinition> tweaks,
        string label,
        string? hostsPath = null)
    {
        var now = DateTime.UtcNow;
        var snapshot = new BackupSnapshot
        {
            Id = $"{now:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N")[..6]}",
            CreatedAtUtc = now,
            Label = label
        };

        var seenReg = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenSvc = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenTask = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var tweak in tweaks)
        {
            snapshot.TweakIds.Add(tweak.Id);

            foreach (var reg in tweak.RegistryActions)
            {
                var key = $"{reg.Hive}|{reg.SubKey}|{reg.ValueName}";
                if (seenReg.Add(key))
                    snapshot.RegistryEntries.Add(RegistryEngine.CaptureBackup(reg));
            }

            foreach (var svc in tweak.ServiceActions)
            {
                if (!seenSvc.Add(svc.ServiceName))
                    continue;
                var st = ServiceEngine.QueryService(svc.ServiceName);
                snapshot.ServiceEntries.Add(new ServiceBackupEntry
                {
                    ServiceName = svc.ServiceName,
                    Existed = st.Exists,
                    OriginalStartType = st.StartType,
                    WasRunning = st.IsRunning
                });
            }

            foreach (var task in tweak.TaskActions)
            {
                var key = $"{task.FolderPath}\\{task.TaskName}";
                if (!seenTask.Add(key))
                    continue;
                var st = TaskSchedulerEngine.QueryTask(task.FolderPath, task.TaskName);
                snapshot.TaskEntries.Add(new ScheduledTaskBackupEntry
                {
                    FolderPath = task.FolderPath,
                    TaskName = task.TaskName,
                    Existed = st.Exists,
                    WasEnabled = st.IsEnabled
                });
            }

            foreach (var hb in tweak.HostsActions)
            {
                if (!seenHosts.Add(hb.BlockId))
                    continue;
                var existing = HostsBlockEngine.ExtractBlockContent(hb.BlockId, hostsPath);
                snapshot.HostsEntries.Add(new HostsBackupEntry
                {
                    BlockId = hb.BlockId,
                    WasPresent = existing is not null,
                    PreviousBlockContent = existing
                });
            }
        }

        return snapshot;
    }

    public static string SaveSnapshot(BackupSnapshot snapshot, string? backupDir = null)
    {
        var dir = backupDir ?? DefaultBackupDirectory;
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"{snapshot.Id}.json");
        var json = JsonSerializer.Serialize(snapshot, JsonOpts);
        File.WriteAllText(path, json);
        return path;
    }

    public static List<BackupSnapshot> ListSnapshots(string? backupDir = null)
    {
        var dir = backupDir ?? DefaultBackupDirectory;
        if (!Directory.Exists(dir))
            return [];

        var list = new List<BackupSnapshot>();
        foreach (var file in Directory.GetFiles(dir, "*.json"))
        {
            try
            {
                var json = File.ReadAllText(file);
                var snap = JsonSerializer.Deserialize<BackupSnapshot>(json, JsonOpts);
                if (snap is not null)
                    list.Add(snap);
            }
            catch
            {
                // Ignore malformed backup file
            }
        }

        return list.OrderByDescending(s => s.CreatedAtUtc).ToList();
    }

    public static void DeleteSnapshot(string snapshotId, string? backupDir = null)
    {
        var dir = backupDir ?? DefaultBackupDirectory;
        var path = Path.Combine(dir, $"{snapshotId}.json");
        if (File.Exists(path))
            File.Delete(path);
    }

    public static List<string> RestoreSnapshot(BackupSnapshot snapshot, string? hostsPath = null)
    {
        var errors = new List<string>();

        foreach (var reg in snapshot.RegistryEntries)
        {
            try
            {
                RegistryEngine.RestoreEntry(reg);
            }
            catch (Exception ex)
            {
                errors.Add($"Реестр {reg.Hive}\\{reg.SubKey}\\{reg.ValueName}: {ex.Message}");
            }
        }

        foreach (var svc in snapshot.ServiceEntries)
        {
            if (!svc.Existed || svc.OriginalStartType == 0)
                continue;
            try
            {
                ServiceEngine.ConfigureService(svc.ServiceName, svc.OriginalStartType, stopIfRunning: false);
            }
            catch (Exception ex)
            {
                errors.Add($"Служба {svc.ServiceName}: {ex.Message}");
            }
        }

        foreach (var task in snapshot.TaskEntries)
        {
            if (!task.Existed)
                continue;
            try
            {
                TaskSchedulerEngine.SetTaskEnabled(task.FolderPath, task.TaskName, task.WasEnabled);
            }
            catch (Exception ex)
            {
                errors.Add($"Задача {task.FolderPath}\\{task.TaskName}: {ex.Message}");
            }
        }

        bool hostsTouched = false;
        foreach (var hb in snapshot.HostsEntries)
        {
            try
            {
                if (hb.WasPresent && !string.IsNullOrEmpty(hb.PreviousBlockContent))
                    HostsBlockEngine.WriteBlockRaw(hb.BlockId, hb.PreviousBlockContent, hostsPath);
                else
                    HostsBlockEngine.RemoveBlock(hb.BlockId, hostsPath);

                hostsTouched = true;
            }
            catch (Exception ex)
            {
                errors.Add($"hosts ({hb.BlockId}): {ex.Message}");
            }
        }

        if (hostsTouched && hostsPath is null)
            AdminHelper.FlushDns();

        return errors;
    }

    public static async Task<(bool Success, string Message)> CreateSystemRestorePointAsync(string description = "CleanWin Backup")
    {
        var safeDesc = description.Replace("'", "''");
        var cmd = $"Checkpoint-Computer -Description '{safeDesc}' -RestorePointType 'MODIFY_SETTINGS'";
        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{cmd}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var proc = Process.Start(psi);
        if (proc is null)
            return (false, "Не удалось запустить PowerShell.");

        var err = await proc.StandardError.ReadToEndAsync().ConfigureAwait(false);
        await proc.WaitForExitAsync().ConfigureAwait(false);

        if (proc.ExitCode == 0)
            return (true, "Точка восстановления Windows успешно создана.");

        return (false, string.IsNullOrWhiteSpace(err)
            ? "Не удалось создать точку восстановления (возможно, защита системы отключена или недавно уже создавалась точка)."
            : err.Trim());
    }
}
