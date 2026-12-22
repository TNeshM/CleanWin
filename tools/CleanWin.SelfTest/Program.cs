using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CleanWin.Core;
using CleanWin.Models;
using Microsoft.Win32;

namespace CleanWin.SelfTest;

internal static class Program
{
    private static int Main()
    {
        Console.WriteLine("Running CleanWin self-tests...");

        TestCatalogIntegrity();
        TestHostsBlockEngine();
        TestRegistryBackupRestore();
        TestLiveReadOnlyScan();
        TestPrivacyAudit();
        TestStartupScanner();
        TestBackgroundProcessScanner();
        TestSignatureVerification();
        TestUserConfigAndProfileDrift();
        TestSha256AndFirewallListing();
        TestDnsResolver();

        Console.WriteLine("ALL SELF-TESTS PASSED.");
        return 0;
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("ASSERTION FAILED: " + message);
    }

    private static void TestCatalogIntegrity()
    {
        var all = TweakCatalog.GetAll();
        Assert(all.Count == 38, $"Expected 38 tweaks, got {all.Count}");

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var t in all)
        {
            Assert(!string.IsNullOrWhiteSpace(t.Id), "Tweak Id is empty");
            Assert(ids.Add(t.Id), $"Duplicate tweak Id: {t.Id}");
            Assert(!string.IsNullOrWhiteSpace(t.Title), $"Empty title for {t.Id}");
            Assert(!string.IsNullOrWhiteSpace(t.Description), $"Empty description for {t.Id}");
            int actionCount = t.RegistryActions.Count + t.ServiceActions.Count + t.TaskActions.Count + t.HostsActions.Count;
            Assert(actionCount > 0, $"Tweak {t.Id} has no actions");
        }

        Assert(all.Any(t => t.InSafePreset), "Safe preset should not be empty");
        Assert(all.Any(t => t.InOptimalPreset), "Optimal preset should not be empty");
        Assert(all.Any(t => t.InMaximumPreset), "Maximum preset should not be empty");
        Assert(all.Any(t => t.Id == "apps.chrome_privacy"), "Chrome privacy tweak missing");
        Assert(all.Any(t => t.Id == "apps.firefox_privacy"), "Firefox privacy tweak missing");
        Console.WriteLine("[PASS] TestCatalogIntegrity (38 tweaks validated)");
    }

    private static void TestHostsBlockEngine()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "CleanWin_HostsTest_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        var hostsFile = Path.Combine(tempDir, "hosts");

        try
        {
            File.WriteAllText(hostsFile, "# User custom entry\n127.0.0.1 mylocal.test\n");

            HostsBlockEngine.ApplyBlock("b1", ["ads.example.com", "invalid domain!", "tracker.example.org"], hostsFile);
            Assert(HostsBlockEngine.IsBlockPresent("b1", hostsFile), "Block b1 should be present");

            HostsBlockEngine.ApplyBlock("b2", ["telemetry.foo.bar"], hostsFile);
            Assert(HostsBlockEngine.IsBlockPresent("b2", hostsFile), "Block b2 should be present");

            // Idempotency
            HostsBlockEngine.ApplyBlock("b1", ["ads.example.com", "tracker.example.org"], hostsFile);
            var content = File.ReadAllText(hostsFile);
            Assert(content.Contains("127.0.0.1 mylocal.test"), "User entry must be preserved");
            Assert(!content.Contains("invalid domain!"), "Invalid domain must be filtered");

            HostsBlockEngine.RemoveBlock("b1", hostsFile);
            Assert(!HostsBlockEngine.IsBlockPresent("b1", hostsFile), "Block b1 should be removed");
            Assert(HostsBlockEngine.IsBlockPresent("b2", hostsFile), "Block b2 must remain");
            Assert(File.ReadAllText(hostsFile).Contains("127.0.0.1 mylocal.test"), "User entry must survive block removal");

            var parsed = HostsBlockEngine.ParseHostsFormat("0.0.0.0 ad.test.com # comment\n127.0.0.1 localhost\n||analytics.test.org^\n");
            Assert(parsed.Count == 2 && parsed.Contains("ad.test.com") && parsed.Contains("analytics.test.org"),
                "ParseHostsFormat failed");

            Console.WriteLine("[PASS] TestHostsBlockEngine");
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    private static void TestRegistryBackupRestore()
    {
        var guid = Guid.NewGuid().ToString("N")[..8];
        var subKey = $@"Software\CleanWin_SelfTest_{guid}";
        var backupDir = Path.Combine(Path.GetTempPath(), "CleanWin_BackupTest_" + guid);

        try
        {
            using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
            using (var k = baseKey.CreateSubKey(subKey, writable: true))
            {
                k!.SetValue("ExistingDword", 42, RegistryValueKind.DWord);
            }

            var dummyTweak = new TweakDefinition
            {
                Id = "test.reg",
                Title = "Test",
                Description = "Test",
                Category = TweakCategory.Ads,
                Risk = RiskLevel.Safe,
                RegistryActions =
                [
                    new(RegistryHive.CurrentUser, subKey, "ExistingDword", RegValueKind.DWord, 0, 42),
                    new(RegistryHive.CurrentUser, subKey, "NewDword", RegValueKind.DWord, 1, null)
                ]
            };

            var snap = BackupManager.CaptureSnapshot([dummyTweak], "SelfTest");
            BackupManager.SaveSnapshot(snap, backupDir);

            foreach (var act in dummyTweak.RegistryActions)
                RegistryEngine.ApplyAction(act);

            Assert(RegistryEngine.MatchesDesired(dummyTweak.RegistryActions[0]), "ExistingDword should match 0");
            Assert(RegistryEngine.MatchesDesired(dummyTweak.RegistryActions[1]), "NewDword should match 1");

            var loaded = BackupManager.ListSnapshots(backupDir).FirstOrDefault();
            Assert(loaded is not null, "Saved snapshot should load");

            var errors = BackupManager.RestoreSnapshot(loaded!);
            Assert(errors.Count == 0, "Restore should succeed without errors");

            var (ex1, _, v1) = RegistryEngine.ReadValue(RegistryHive.CurrentUser, subKey, "ExistingDword");
            var (ex2, _, _) = RegistryEngine.ReadValue(RegistryHive.CurrentUser, subKey, "NewDword");
            Assert(ex1 && Convert.ToInt32(v1) == 42, "ExistingDword must be restored to 42");
            Assert(!ex2, "NewDword must be deleted on restore because it did not exist");

            Console.WriteLine("[PASS] TestRegistryBackupRestore");
        }
        finally
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
            baseKey.DeleteSubKeyTree(subKey, throwOnMissingSubKey: false);
            if (Directory.Exists(backupDir))
                Directory.Delete(backupDir, recursive: true);
        }
    }

    private static void TestLiveReadOnlyScan()
    {
        var defs = TweakCatalog.GetAll();
        var scan = TweakExecutor.ScanAllAsync(defs).GetAwaiter().GetResult();
        Assert(scan.Count == defs.Count, "Every tweak must return a scan result");

        foreach (var kv in scan)
        {
            Assert(kv.Value.Status != TweakStatus.Unknown, $"Tweak {kv.Key} returned Unknown status");
        }

        Console.WriteLine($"[PASS] TestLiveReadOnlyScan ({scan.Count} tweaks scanned cleanly on live OS)");
    }

    private static void TestPrivacyAudit()
    {
        var defs = TweakCatalog.GetAll();
        var scan = TweakExecutor.ScanAllAsync(defs).GetAwaiter().GetResult();
        var channels = PrivacyAuditEngine.Evaluate(scan);
        Assert(channels.Count == 8, $"Expected 8 privacy channels, got {channels.Count}");
        foreach (var ch in channels)
        {
            Assert(!string.IsNullOrWhiteSpace(ch.Title), "Channel title is empty");
            Assert(ch.TotalCount > 0, $"Channel {ch.Id} has 0 measures");
        }
        Console.WriteLine($"[PASS] TestPrivacyAudit ({channels.Count} channels evaluated)");
    }

    private static void TestStartupScanner()
    {
        var items = StartupEngine.ScanAllAsync().GetAwaiter().GetResult();
        Assert(items is not null, "StartupEngine returned null");
        Console.WriteLine($"[PASS] TestStartupScanner ({items!.Count} startup/task items scanned)");
    }

    private static void TestBackgroundProcessScanner()
    {
        var totalRam = BackgroundProcessEngine.GetTotalPhysicalMemoryMb();
        Assert(totalRam > 1000, $"Expected total RAM > 1000 MB, got {totalRam}");

        var xrayDesc = BackgroundProcessEngine.DescribeProcess("xray", null, null);
        Assert(xrayDesc.Contains("VPN", StringComparison.OrdinalIgnoreCase), $"Unexpected xray description: {xrayDesc}");

        var tcp = BackgroundProcessEngine.GetActiveTcpConnectionsByPid();
        var groups = BackgroundProcessEngine.ScanAsync().GetAwaiter().GetResult();
        Assert(groups.Count > 0, "Expected running process groups on OS");
        Assert(tcp is not null, "TCP table lookup returned null");

        int withPaths = groups.Count(g => !string.IsNullOrEmpty(g.ExecutablePath));
        int validSig = groups.Count(g => g.Signature.Status == SignatureStatus.Valid);
        int unsignedSig = groups.Count(g => g.Signature.Status == SignatureStatus.Unsigned);
        Assert(withPaths > 10, $"Expected > 10 groups with resolved exe paths, got {withPaths}");
        Assert(validSig > 5, $"Expected > 5 signed process groups, got {validSig}");
        Console.WriteLine($"[PASS] TestBackgroundProcessScanner ({groups.Count} groups, {withPaths} with paths, signed={validSig}, unsigned={unsignedSig}, {tcp!.Count} PIDs with TCP, TotalRAM={totalRam:0.#} MB)");
    }

    private static void TestSignatureVerification()
    {
        var signedCandidates = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
            @"C:\Program Files\dotnet\dotnet.exe"
        };
        var signedPath = signedCandidates.FirstOrDefault(File.Exists);
        Assert(signedPath is not null, "No signed Windows binary found for test");

        var valid = SignatureEngine.VerifyFile(signedPath);
        Assert(valid.Status == SignatureStatus.Valid, $"Expected Valid signature for {signedPath}, got {valid.Status}: {valid.Detail}");
        Assert(valid.SignerName.Contains("Microsoft", StringComparison.OrdinalIgnoreCase), $"Expected Microsoft signer, got '{valid.SignerName}'");

        var selfExe = Environment.ProcessPath;
        Assert(!string.IsNullOrEmpty(selfExe) && File.Exists(selfExe), "SelfTest ProcessPath missing");
        var unsigned = SignatureEngine.VerifyFile(selfExe);
        Assert(unsigned.Status == SignatureStatus.Unsigned, $"Expected Unsigned for dev build {selfExe}, got {unsigned.Status}");

        Console.WriteLine($"[PASS] TestSignatureVerification (signed='{valid.SignerName}', devBuild={unsigned.Status})");
    }

    private static void TestUserConfigAndProfileDrift()
    {
        var tempCfg = Path.Combine(Path.GetTempPath(), $"CleanWin_Cfg_{Guid.NewGuid():N}.json");
        try
        {
            var cfg = new UserConfig
            {
                SavedProfileTweakIds = ["t1", "t2", "t3"],
                StartupGuardEnabled = true
            };
            UserConfigStore.SetTrusted(cfg, @"C:\Tools\xray.exe", true);
            UserConfigStore.Save(cfg, tempCfg);

            var loaded = UserConfigStore.Load(tempCfg);
            Assert(UserConfigStore.IsTrusted(loaded, @"C:\Tools\xray.exe", "xray"), "Trusted entry should persist");
            Assert(loaded.StartupGuardEnabled, "StartupGuardEnabled should persist");

            var fakeScan = new Dictionary<string, TweakScanResult>
            {
                ["t1"] = new("t1", TweakStatus.Disabled, ""),
                ["t2"] = new("t2", TweakStatus.Active, ""),
                ["t3"] = new("t3", TweakStatus.Partial, "")
            };
            var drifted = UserConfigStore.GetDriftedTweakIds(loaded, fakeScan);
            Assert(drifted.Count == 2 && drifted.Contains("t2") && drifted.Contains("t3"), "Drift detection failed");

            Console.WriteLine("[PASS] TestUserConfigAndProfileDrift");
        }
        finally
        {
            if (File.Exists(tempCfg)) File.Delete(tempCfg);
        }
    }

    private static void TestSha256AndFirewallListing()
    {
        var selfExe = Environment.ProcessPath;
        var hash = SignatureEngine.ComputeSha256(selfExe);
        Assert(!string.IsNullOrEmpty(hash) && hash.Length == 64, $"Expected 64-char SHA-256, got '{hash}'");

        var rules = FirewallManager.ListCleanWinRules();
        Assert(rules is not null, "FirewallManager returned null");

        Console.WriteLine($"[PASS] TestSha256AndFirewallListing (sha256={hash![..12]}..., fwRules={rules!.Count})");
    }

    private static void TestDnsResolver()
    {
        DnsResolveEngine.ResolveIpsAsync(["1.1.1.1"], timeoutMs: 800).GetAwaiter().GetResult();
        var formatted = DnsResolveEngine.FormatEndpoint("1.1.1.1:443");
        Assert(formatted.Contains("1.1.1.1:443"), $"Unexpected endpoint format: {formatted}");
        Console.WriteLine($"[PASS] TestDnsResolver (1.1.1.1:443 -> '{formatted}')");
    }
}
