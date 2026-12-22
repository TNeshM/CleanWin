using System.Collections.Generic;

namespace CleanWin.Models;

public enum PrivacyChannelStatus
{
    Collecting,
    Partial,
    Protected
}

public sealed class PrivacyChannelItem
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string WhatIsCollected { get; init; }
    public required IReadOnlyList<string> TweakIds { get; init; }
    public int ProtectedCount { get; set; }
    public int TotalCount { get; set; }
    public PrivacyChannelStatus Status { get; set; }
}

public enum StartupSource
{
    RegistryHkcu,
    RegistryHklm,
    RegistryHklmWow64,
    StartupFolderUser,
    StartupFolderCommon,
    ScheduledTask
}

public sealed class StartupItem
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required StartupSource Source { get; init; }
    public required string SourceLabel { get; init; }
    public required string Command { get; init; }
    public string? ExecutablePath { get; init; }
    public bool IsEnabled { get; set; }
    public bool IsSystemCritical { get; init; }
    public bool RequiresAdmin { get; init; }
    public string Hint { get; init; } = string.Empty;
    public string? TaskFolder { get; init; }
    public string? TaskName { get; init; }
    public string? RegistryValueName { get; init; }
    public SignatureInfo Signature { get; init; } = new(SignatureStatus.Unknown, string.Empty, string.Empty);
}

public enum SignatureStatus
{
    Unknown,
    Valid,
    Unsigned,
    Invalid
}

public sealed record SignatureInfo(
    SignatureStatus Status,
    string SignerName,
    string Detail);

public sealed class BackgroundAppGroup
{
    public required string ProcessName { get; init; }
    public required string DisplayName { get; init; }
    public string? ExecutablePath { get; init; }
    public required List<int> ProcessIds { get; init; }
    public int InstanceCount => ProcessIds.Count;
    public double MemoryMb { get; init; }
    public bool HasVisibleWindow { get; init; }
    public int ActiveTcpConnections { get; init; }
    public string RemoteEndpointsSummary { get; init; } = string.Empty;
    public bool IsFirewallBlocked { get; set; }
    public bool IsProtectedSystem { get; init; }
    public string BadgeText { get; init; } = string.Empty;
    public string Publisher { get; init; } = string.Empty;
    public string WhatIsThis { get; init; } = string.Empty;
    public SignatureInfo Signature { get; init; } = new(SignatureStatus.Unknown, string.Empty, string.Empty);
}
