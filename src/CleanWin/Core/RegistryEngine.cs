using System;
using System.Globalization;
using CleanWin.Models;
using Microsoft.Win32;

namespace CleanWin.Core;

public static class RegistryEngine
{
    public static (bool Exists, RegistryValueKind? Kind, object? Value) ReadValue(
        RegistryHive hive, string subKey, string valueName)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(subKey, writable: false);
            if (key is null)
                return (false, null, null);

            var val = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (val is null)
                return (false, null, null);

            var kind = key.GetValueKind(valueName);
            return (true, kind, val);
        }
        catch
        {
            return (false, null, null);
        }
    }

    public static bool MatchesDesired(RegistryAction action)
    {
        var (exists, _, value) = ReadValue(action.Hive, action.SubKey, action.ValueName);
        if (!exists || value is null)
            return false;

        return action.ValueKind switch
        {
            RegValueKind.DWord => Convert.ToInt64(value, CultureInfo.InvariantCulture)
                                  == Convert.ToInt64(action.DesiredValue, CultureInfo.InvariantCulture),
            RegValueKind.QWord => Convert.ToInt64(value, CultureInfo.InvariantCulture)
                                  == Convert.ToInt64(action.DesiredValue, CultureInfo.InvariantCulture),
            RegValueKind.String => string.Equals(
                Convert.ToString(value, CultureInfo.InvariantCulture),
                Convert.ToString(action.DesiredValue, CultureInfo.InvariantCulture),
                StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    public static RegistryBackupEntry CaptureBackup(RegistryAction action)
    {
        var (exists, kind, value) = ReadValue(action.Hive, action.SubKey, action.ValueName);
        return new RegistryBackupEntry
        {
            Hive = action.Hive.ToString(),
            SubKey = action.SubKey,
            ValueName = action.ValueName,
            Existed = exists,
            ValueKind = kind,
            SerializedValue = exists && value is not null
                ? Convert.ToString(value, CultureInfo.InvariantCulture)
                : null
        };
    }

    public static void ApplyAction(RegistryAction action)
    {
        using var baseKey = RegistryKey.OpenBaseKey(action.Hive, RegistryView.Registry64);
        using var key = baseKey.CreateSubKey(action.SubKey, writable: true)
            ?? throw new InvalidOperationException($"Не удалось открыть ключ реестра: {action.Hive}\\{action.SubKey}");

        switch (action.ValueKind)
        {
            case RegValueKind.DWord:
                key.SetValue(action.ValueName, Convert.ToInt32(action.DesiredValue, CultureInfo.InvariantCulture), RegistryValueKind.DWord);
                break;
            case RegValueKind.QWord:
                key.SetValue(action.ValueName, Convert.ToInt64(action.DesiredValue, CultureInfo.InvariantCulture), RegistryValueKind.QWord);
                break;
            case RegValueKind.String:
                key.SetValue(action.ValueName, Convert.ToString(action.DesiredValue, CultureInfo.InvariantCulture) ?? string.Empty, RegistryValueKind.String);
                break;
            default:
                throw new NotSupportedException($"Неподдерживаемый тип реестра: {action.ValueKind}");
        }
    }

    public static void RevertAction(RegistryAction action)
    {
        using var baseKey = RegistryKey.OpenBaseKey(action.Hive, RegistryView.Registry64);
        using var key = baseKey.OpenSubKey(action.SubKey, writable: true);
        if (key is null)
            return;

        if (action.RevertValue is null)
        {
            key.DeleteValue(action.ValueName, throwOnMissingValue: false);
            return;
        }

        var kind = action.ValueKind switch
        {
            RegValueKind.DWord => RegistryValueKind.DWord,
            RegValueKind.QWord => RegistryValueKind.QWord,
            RegValueKind.String => RegistryValueKind.String,
            _ => RegistryValueKind.DWord
        };

        object val = kind switch
        {
            RegistryValueKind.DWord => Convert.ToInt32(action.RevertValue, CultureInfo.InvariantCulture),
            RegistryValueKind.QWord => Convert.ToInt64(action.RevertValue, CultureInfo.InvariantCulture),
            _ => Convert.ToString(action.RevertValue, CultureInfo.InvariantCulture) ?? string.Empty
        };

        key.SetValue(action.ValueName, val, kind);
    }

    public static void RestoreEntry(RegistryBackupEntry entry)
    {
        if (!Enum.TryParse<RegistryHive>(entry.Hive, out var hive))
            throw new InvalidOperationException($"Неизвестный раздел реестра: {entry.Hive}");

        using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);

        if (!entry.Existed)
        {
            using var key = baseKey.OpenSubKey(entry.SubKey, writable: true);
            key?.DeleteValue(entry.ValueName, throwOnMissingValue: false);
            return;
        }

        using var writableKey = baseKey.CreateSubKey(entry.SubKey, writable: true)
            ?? throw new InvalidOperationException($"Не удалось открыть ключ реестра: {entry.Hive}\\{entry.SubKey}");

        var kind = entry.ValueKind ?? RegistryValueKind.String;
        var raw = entry.SerializedValue ?? string.Empty;

        object restored = kind switch
        {
            RegistryValueKind.DWord => int.Parse(raw, CultureInfo.InvariantCulture),
            RegistryValueKind.QWord => long.Parse(raw, CultureInfo.InvariantCulture),
            _ => raw
        };

        writableKey.SetValue(entry.ValueName, restored, kind);
    }
}
