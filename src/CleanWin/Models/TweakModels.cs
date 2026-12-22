using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace CleanWin.Models;

public enum TweakCategory
{
    Ads,
    Telemetry,
    Services,
    Tasks,
    AppsAndAI,
    Network
}

public enum RiskLevel
{
    Safe,
    Moderate,
    Caution
}

public enum TweakStatus
{
    Unknown,
    Disabled, // Tweak is applied (ad/telemetry/service is turned OFF)
    Active,   // Default Windows behavior (ad/telemetry/service is ON)
    Partial,
    NotPresent
}

public enum PresetKind
{
    Safe,
    Optimal,
    Maximum
}

public enum RegValueKind
{
    DWord,
    QWord,
    String
}

public sealed record RegistryAction(
    RegistryHive Hive,
    string SubKey,
    string ValueName,
    RegValueKind ValueKind,
    object DesiredValue,
    object? RevertValue = null);

public sealed record ServiceAction(
    string ServiceName,
    uint DesiredStartType = 4, // 4 = Disabled, 3 = Manual, 2 = Auto
    bool StopService = true);

public sealed record ScheduledTaskAction(
    string FolderPath,
    string TaskName);

public sealed record HostsBlockAction(
    string BlockId,
    string DisplayLabel,
    IReadOnlyList<string> Domains,
    string? OnlineSourceUrl = null);

public sealed class TweakDefinition
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required TweakCategory Category { get; init; }
    public required RiskLevel Risk { get; init; }
    public bool RequiresAdmin { get; init; }
    public bool InSafePreset { get; init; }
    public bool InOptimalPreset { get; init; }
    public bool InMaximumPreset { get; init; }

    public IReadOnlyList<RegistryAction> RegistryActions { get; init; } = [];
    public IReadOnlyList<ServiceAction> ServiceActions { get; init; } = [];
    public IReadOnlyList<ScheduledTaskAction> TaskActions { get; init; } = [];
    public IReadOnlyList<HostsBlockAction> HostsActions { get; init; } = [];
}

public sealed record TweakScanResult(
    string TweakId,
    TweakStatus Status,
    string DetailText);

public sealed record ApplyResult(
    string TweakId,
    bool Success,
    string Message);

public sealed class BloatAppItem
{
    public required string PackageNamePattern { get; init; }
    public required string DisplayName { get; init; }
    public required string Description { get; init; }
    public string? InstalledFullName { get; set; }
    public bool IsInstalled => !string.IsNullOrEmpty(InstalledFullName);
    public bool IsSelected { get; set; }
}
