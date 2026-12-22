using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CleanWin.Models;

namespace CleanWin.Core;

public static class TweakExecutor
{
    public static Task<Dictionary<string, TweakScanResult>> ScanAllAsync(
        IReadOnlyList<TweakDefinition> tweaks,
        string? hostsPath = null)
    {
        return Task.Run(() =>
        {
            var results = new Dictionary<string, TweakScanResult>(tweaks.Count, StringComparer.OrdinalIgnoreCase);
            foreach (var tweak in tweaks)
            {
                results[tweak.Id] = ScanSingle(tweak, hostsPath);
            }
            return results;
        });
    }

    public static TweakScanResult ScanSingle(TweakDefinition tweak, string? hostsPath = null)
    {
        int totalChecks = 0;
        int disabledCount = 0;
        int missingCount = 0;
        var details = new List<string>();

        foreach (var reg in tweak.RegistryActions)
        {
            totalChecks++;
            if (RegistryEngine.MatchesDesired(reg))
            {
                disabledCount++;
                details.Add($"[OK] {reg.Hive}\\{reg.SubKey} -> {reg.ValueName}");
            }
            else
            {
                details.Add($"[АКТИВНО] {reg.Hive}\\{reg.SubKey} -> {reg.ValueName}");
            }
        }

        foreach (var svc in tweak.ServiceActions)
        {
            totalChecks++;
            var st = ServiceEngine.QueryService(svc.ServiceName);
            if (!st.Exists && st.Error is null)
            {
                missingCount++;
                details.Add($"[НЕТ В ОС] Служба {svc.ServiceName}");
            }
            else if (st.Exists && st.StartType == svc.DesiredStartType)
            {
                disabledCount++;
                details.Add($"[ОТКЛ] Служба {svc.ServiceName} (StartType={st.StartType})");
            }
            else
            {
                var errSuffix = st.Error is not null ? $" ({st.Error})" : $" (StartType={st.StartType}, Running={st.IsRunning})";
                details.Add($"[ВКЛ] Служба {svc.ServiceName}{errSuffix}");
            }
        }

        foreach (var task in tweak.TaskActions)
        {
            totalChecks++;
            var st = TaskSchedulerEngine.QueryTask(task.FolderPath, task.TaskName);
            if (!st.Exists && st.Error is null)
            {
                missingCount++;
                details.Add($"[НЕТ В ОС] Задача {task.FolderPath}\\{task.TaskName}");
            }
            else if (st.Exists && !st.IsEnabled)
            {
                disabledCount++;
                details.Add($"[ОТКЛ] Задача {task.TaskName}");
            }
            else
            {
                details.Add($"[ВКЛ] Задача {task.TaskName}");
            }
        }

        foreach (var hb in tweak.HostsActions)
        {
            totalChecks++;
            if (HostsBlockEngine.IsBlockPresent(hb.BlockId, hostsPath))
            {
                disabledCount++;
                details.Add($"[OK] hosts блок '{hb.BlockId}' ({hb.Domains.Count} доменов)");
            }
            else
            {
                details.Add($"[НЕТ] hosts блок '{hb.BlockId}'");
            }
        }

        TweakStatus status;
        if (totalChecks == 0 || missingCount == totalChecks)
            status = TweakStatus.NotPresent;
        else if (disabledCount == totalChecks - missingCount && disabledCount > 0)
            status = TweakStatus.Disabled;
        else if (disabledCount == 0)
            status = TweakStatus.Active;
        else
            status = TweakStatus.Partial;

        return new TweakScanResult(tweak.Id, status, string.Join(Environment.NewLine, details));
    }

    public static Task<(BackupSnapshot? Snapshot, List<ApplyResult> Results)> ApplyTweaksAsync(
        IReadOnlyList<TweakDefinition> tweaks,
        IProgress<string>? progress = null,
        string? hostsPath = null,
        string? backupDir = null)
    {
        return Task.Run(() =>
        {
            var results = new List<ApplyResult>(tweaks.Count);
            if (tweaks.Count == 0)
                return ((BackupSnapshot?)null, results);

            progress?.Report("Создание резервной копии текущих параметров...");
            var snapshot = BackupManager.CaptureSnapshot(tweaks, $"Перед применением ({tweaks.Count} твиков)", hostsPath);
            BackupManager.SaveSnapshot(snapshot, backupDir);

            bool hostsTouched = false;

            foreach (var tweak in tweaks)
            {
                progress?.Report($"Применение: {tweak.Title}...");
                try
                {
                    foreach (var reg in tweak.RegistryActions)
                        RegistryEngine.ApplyAction(reg);

                    foreach (var svc in tweak.ServiceActions)
                        ServiceEngine.ConfigureService(svc.ServiceName, svc.DesiredStartType, svc.StopService);

                    foreach (var task in tweak.TaskActions)
                        TaskSchedulerEngine.SetTaskEnabled(task.FolderPath, task.TaskName, false);

                    foreach (var hb in tweak.HostsActions)
                    {
                        HostsBlockEngine.ApplyBlock(hb.BlockId, hb.Domains, hostsPath);
                        hostsTouched = true;
                    }

                    results.Add(new ApplyResult(tweak.Id, true, $"Отключено: {tweak.Title}"));
                }
                catch (Exception ex)
                {
                    results.Add(new ApplyResult(tweak.Id, false, $"Ошибка ({tweak.Title}): {ex.Message}"));
                }
            }

            if (hostsTouched && hostsPath is null)
                AdminHelper.FlushDns();

            return (snapshot, results);
        });
    }

    public static Task<List<ApplyResult>> RevertTweaksAsync(
        IReadOnlyList<TweakDefinition> tweaks,
        IProgress<string>? progress = null,
        string? hostsPath = null)
    {
        return Task.Run(() =>
        {
            var results = new List<ApplyResult>(tweaks.Count);
            bool hostsTouched = false;

            foreach (var tweak in tweaks)
            {
                progress?.Report($"Откат: {tweak.Title}...");
                try
                {
                    foreach (var reg in tweak.RegistryActions)
                        RegistryEngine.RevertAction(reg);

                    foreach (var svc in tweak.ServiceActions)
                        ServiceEngine.ConfigureService(svc.ServiceName, 3, stopIfRunning: false); // 3 = Manual

                    foreach (var task in tweak.TaskActions)
                        TaskSchedulerEngine.SetTaskEnabled(task.FolderPath, task.TaskName, true);

                    foreach (var hb in tweak.HostsActions)
                    {
                        HostsBlockEngine.RemoveBlock(hb.BlockId, hostsPath);
                        hostsTouched = true;
                    }

                    results.Add(new ApplyResult(tweak.Id, true, $"Восстановлено по умолчанию: {tweak.Title}"));
                }
                catch (Exception ex)
                {
                    results.Add(new ApplyResult(tweak.Id, false, $"Ошибка отката ({tweak.Title}): {ex.Message}"));
                }
            }

            if (hostsTouched && hostsPath is null)
                AdminHelper.FlushDns();

            return results;
        });
    }
}
