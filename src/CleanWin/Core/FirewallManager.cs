using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CleanWin.Models;
using Microsoft.Win32;

namespace CleanWin.Core;

public static class FirewallManager
{
    private const string RulesSubKey = @"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallRules";

    public static List<FirewallRuleItem> ListCleanWinRules()
    {
        var list = new List<FirewallRuleItem>();
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(RulesSubKey, writable: false);
            if (key is null) return list;

            foreach (var valName in key.GetValueNames())
            {
                var raw = Convert.ToString(key.GetValue(valName));
                if (string.IsNullOrEmpty(raw)) continue;
                if (!raw.Contains("Active=TRUE", StringComparison.OrdinalIgnoreCase)) continue;

                var ruleName = ExtractField(raw, "Name=");
                if (string.IsNullOrEmpty(ruleName) ||
                    !ruleName.StartsWith("CleanWin Block:", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var appRaw = ExtractField(raw, "App=");
                var appPath = string.IsNullOrEmpty(appRaw)
                    ? string.Empty
                    : Environment.ExpandEnvironmentVariables(appRaw);

                var displayName = ruleName["CleanWin Block:".Length..].Trim();
                list.Add(new FirewallRuleItem(
                    RuleName: ruleName,
                    DisplayName: displayName,
                    ExecutablePath: appPath,
                    FileExists: !string.IsNullOrEmpty(appPath) && File.Exists(appPath)));
            }
        }
        catch
        {
            // Ignore if inaccessible
        }

        return list.OrderBy(r => r.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static async Task<(bool Success, string Message)> RemoveRuleByNameAsync(string ruleName)
    {
        var safeName = ruleName.Replace("\"", string.Empty);
        var psi = new ProcessStartInfo
        {
            FileName = "netsh.exe",
            Arguments = $"advfirewall firewall delete rule name=\"{safeName}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var proc = Process.Start(psi);
        if (proc is null)
            return (false, "Не удалось запустить netsh.exe.");

        var outText = await proc.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
        var errText = await proc.StandardError.ReadToEndAsync().ConfigureAwait(false);
        await proc.WaitForExitAsync().ConfigureAwait(false);

        if (proc.ExitCode == 0)
            return (true, $"Правило Firewall удалено: {ruleName}");

        var msg = !string.IsNullOrWhiteSpace(errText) ? errText.Trim() : outText.Trim();
        return (false, $"Не удалось удалить правило: {msg}");
    }

    public static Task<(bool Success, string Message)> AddBlockRuleAsync(string exePath, string displayName) =>
        BackgroundProcessEngine.SetFirewallBlockAsync(exePath, displayName, block: true);

    private static string? ExtractField(string raw, string prefix)
    {
        int idx = raw.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return null;
        int start = idx + prefix.Length;
        int end = raw.IndexOf('|', start);
        return (end > start ? raw[start..end] : raw[start..]).Trim();
    }
}
