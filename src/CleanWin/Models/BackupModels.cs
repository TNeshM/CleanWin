using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace CleanWin.Models;

public sealed class RegistryBackupEntry
{
    public required string Hive { get; set; }
    public required string SubKey { get; set; }
    public required string ValueName { get; set; }
    public bool Existed { get; set; }
    public RegistryValueKind? ValueKind { get; set; }
    public string? SerializedValue { get; set; }
}

public sealed class ServiceBackupEntry
{
    public required string ServiceName { get; set; }
    public bool Existed { get; set; }
    public uint OriginalStartType { get; set; }
    public bool WasRunning { get; set; }
}

public sealed class ScheduledTaskBackupEntry
{
    public required string FolderPath { get; set; }
    public required string TaskName { get; set; }
    public bool Existed { get; set; }
    public bool WasEnabled { get; set; }
}

public sealed class HostsBackupEntry
{
    public required string BlockId { get; set; }
    public bool WasPresent { get; set; }
    public string? PreviousBlockContent { get; set; }
}

public sealed class BackupSnapshot
{
    public required string Id { get; set; }
    public required DateTime CreatedAtUtc { get; set; }
    public required string Label { get; set; }
    public List<string> TweakIds { get; set; } = [];
    public List<RegistryBackupEntry> RegistryEntries { get; set; } = [];
    public List<ServiceBackupEntry> ServiceEntries { get; set; } = [];
    public List<ScheduledTaskBackupEntry> TaskEntries { get; set; } = [];
    public List<HostsBackupEntry> HostsEntries { get; set; } = [];
}
