using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CleanWin.Models;
using Microsoft.Win32;

namespace CleanWin.Core;

public static class UserConfigStore
{
    private const string RunSubKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AutoStartValueName = "CleanWin";

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true
    };

    public static string DefaultConfigPath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CleanWin",
            "config.json");

    public static UserConfig Load(string? configPath = null)
    {
        var path = configPath ?? DefaultConfigPath;
        if (!File.Exists(path))
            return new UserConfig();

        try
        {
            var json = File.ReadAllText(path);
            var cfg = JsonSerializer.Deserialize<UserConfig>(json, JsonOpts) ?? new UserConfig();
            cfg.TrustedEntries = new HashSet<string>(cfg.TrustedEntries, StringComparer.OrdinalIgnoreCase);
            cfg.KnownStartupIds = new HashSet<string>(cfg.KnownStartupIds, StringComparer.OrdinalIgnoreCase);
            return cfg;
        }
        catch
        {
            return new UserConfig();
        }
    }

    public static void Save(UserConfig config, string? configPath = null)
    {
        var path = configPath ?? DefaultConfigPath;
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(config, JsonOpts);
        File.WriteAllText(path, json);
    }

    public static string GetTrustKey(string? exePath, string processName) =>
        !string.IsNullOrWhiteSpace(exePath) ? exePath : processName;

    public static bool IsTrusted(UserConfig config, string? exePath, string processName)
    {
        if (!string.IsNullOrWhiteSpace(exePath) && config.TrustedEntries.Contains(exePath))
            return true;
        return !string.IsNullOrWhiteSpace(processName) && config.TrustedEntries.Contains(processName);
    }

    public static void SetTrusted(UserConfig config, string key, bool trusted)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        if (trusted) config.TrustedEntries.Add(key);
        else config.TrustedEntries.Remove(key);
    }

    public static List<string> GetDriftedTweakIds(
        UserConfig config,
        IReadOnlyDictionary<string, TweakScanResult> scan)
    {
        var drifted = new List<string>();
        foreach (var id in config.SavedProfileTweakIds)
        {
            if (!scan.TryGetValue(id, out var res)) continue;
            if (res.Status == TweakStatus.Active || res.Status == TweakStatus.Partial)
                drifted.Add(id);
        }
        return drifted;
    }

    public static bool IsAutoStartEnabled()
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(RunSubKey, writable: false);
            var val = key?.GetValue(AutoStartValueName) as string;
            return !string.IsNullOrWhiteSpace(val);
        }
        catch
        {
            return false;
        }
    }

    public static void SetAutoStartEnabled(bool enabled)
    {
        using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
        using var key = baseKey.CreateSubKey(RunSubKey, writable: true)
            ?? throw new InvalidOperationException("Не удалось открыть ключ автозапуска HKCU\\...\\Run.");

        if (!enabled)
        {
            key.DeleteValue(AutoStartValueName, throwOnMissingValue: false);
            return;
        }

        var exePath = Environment.ProcessPath
            ?? throw new InvalidOperationException("Не удалось определить путь к CleanWin.exe.");
        key.SetValue(AutoStartValueName, $"\"{exePath}\" --tray", RegistryValueKind.String);
    }
}
