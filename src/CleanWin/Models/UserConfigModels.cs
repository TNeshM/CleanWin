using System;
using System.Collections.Generic;

namespace CleanWin.Models;

public sealed class UserConfig
{
    public HashSet<string> TrustedEntries { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> SavedProfileTweakIds { get; set; } = [];
    public HashSet<string> KnownStartupIds { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public bool StartupGuardEnabled { get; set; }
    public bool MinimizeToTrayWhenGuardEnabled { get; set; } = true;
}

public sealed record FirewallRuleItem(
    string RuleName,
    string DisplayName,
    string ExecutablePath,
    bool FileExists);
