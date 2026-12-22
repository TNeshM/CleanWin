using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using CleanWin.Models;
using Microsoft.Win32;

namespace CleanWin.Core;

public static class BackgroundProcessEngine
{
    private const int AF_INET = 2;
    private const int TCP_TABLE_OWNER_PID_ALL = 5;
    private const uint MIB_TCP_STATE_SYN_SENT = 3;
    private const uint MIB_TCP_STATE_ESTAB = 5;
    private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

    private static readonly HashSet<string> ProtectedProcessNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "System", "Idle", "Registry", "smss", "csrss", "wininit", "winlogon",
        "services", "lsass", "lsm", "svchost", "dwm", "fontdrvhost", "sihost",
        "taskhostw", "explorer", "ctfmon", "RuntimeBroker", "ShellExperienceHost",
        "StartMenuExperienceHost", "SearchHost", "SearchIndexer", "TextInputHost",
        "MsMpEng", "NisSrv", "MpDefenderCoreService", "MsSense", "SenseIR", "SgrmBroker",
        "SecurityHealthService", "SecurityHealthSystray", "audiodg", "spoolsv",
        "WmiPrvSE", "conhost", "dllhost", "CleanWin"
    };

    private static readonly Dictionary<string, string> KnownProcessDescriptions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["xray"] = "Ядро Xray / V2Ray — VPN или прокси-клиент (v2rayN, Nekoray, Amnezia, Hiddify и т.п.).",
        ["v2ray"] = "Ядро V2Ray — прокси / VPN-клиент.",
        ["sing-box"] = "Ядро sing-box — универсальный прокси / VPN-клиент.",
        ["clash"] = "Ядро Clash — прокси / VPN-маршрутизатор.",
        ["tailscaled"] = "Служба Tailscale — ваша защищённая mesh-VPN сеть между устройствами.",
        ["wireguard"] = "Служба туннеля WireGuard VPN.",
        ["openvpn"] = "Служба OpenVPN.",
        ["gamingservices"] = "Служба Microsoft Gaming Services (нужна для игр из Microsoft Store / Xbox Game Pass).",
        ["XboxPcAppFT"] = "Фоновый компонент приложения Xbox для ПК.",
        ["msedge"] = "Microsoft Edge — браузер часто оставляет фоновые вкладки и Startup Boost после закрытия.",
        ["chrome"] = "Google Chrome — фоновые процессы браузера и расширений.",
        ["firefox"] = "Mozilla Firefox.",
        ["opera"] = "Браузер Opera.",
        ["OneDrive"] = "Клиент облачной синхронизации Microsoft OneDrive.",
        ["OneDrive.Sync.Service"] = "Фоновая служба синхронизации Microsoft OneDrive.",
        ["MEGAsync"] = "Клиент синхронизации облачного диска MEGA.",
        ["claude"] = "Десктопный клиент Claude (Electron) — может висеть в фоне после старта системы.",
        ["Discord"] = "Мессенджер Discord — часто остаётся в фоне/трее.",
        ["Telegram"] = "Мессенджер Telegram Desktop.",
        ["Spotify"] = "Музыкальный клиент Spotify.",
        ["Steam"] = "Клиент Steam и его фоновый оверлей/загрузчик.",
        ["steamwebhelper"] = "Встроенный браузер Steam (часто потребляет заметный объём ОЗУ).",
        ["EpicGamesLauncher"] = "Лаунчер Epic Games.",
        ["FXServer"] = "Сервер FiveM (Cfx.re Platform Server) — локальный игровой сервер GTA V.",
        ["saby"] = "Клиент СБИС / Saby (Тензор) — электронный документооборот и отчётность.",
        ["RemotePcHost"] = "Агент удалённого доступа RemotePC — принимает входящие подключения к этому ПК.",
        ["AnyDesk"] = "Клиент удалённого рабочего стола AnyDesk.",
        ["TeamViewer"] = "Клиент удалённого рабочего стола TeamViewer.",
        ["nvcontainer"] = "Фоновый контейнер NVIDIA (драйвер, GeForce Experience / NVIDIA App, телеметрия).",
        ["NVDisplay.Container"] = "Служба дисплея драйвера NVIDIA.",
        ["GoogleUpdate"] = "Фоновый апдейтер Google.",
        ["MicrosoftEdgeUpdate"] = "Фоновый апдейтер Microsoft Edge.",
        ["AdobeARM"] = "Фоновый апдейтер Adobe Acrobat / Reader.",
        ["Creative Cloud"] = "Фоновый менеджер и телеметрия Adobe Creative Cloud."
    };

    [StructLayout(LayoutKind.Sequential)]
    private struct MIB_TCPROW_OWNER_PID
    {
        public uint dwState;
        public uint dwLocalAddr;
        public uint dwLocalPort;
        public uint dwRemoteAddr;
        public uint dwRemotePort;
        public int dwOwningPid;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("iphlpapi.dll", SetLastError = true)]
    private static extern uint GetExtendedTcpTable(
        IntPtr pTcpTable,
        ref int dwOutBufLen,
        bool sort,
        int ipVersion,
        int tblClass,
        uint reserved);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool QueryFullProcessImageNameW(IntPtr hProcess, uint dwFlags, char[] lpExeName, ref uint lpdwSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    public static double GetTotalPhysicalMemoryMb()
    {
        try
        {
            var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
            if (GlobalMemoryStatusEx(ref mem))
                return Math.Round(mem.ullTotalPhys / (1024.0 * 1024.0), 1);
        }
        catch
        {
            // Ignore
        }
        return 0;
    }

    private static string? TryGetExecutablePath(Process proc)
    {
        IntPtr hProc = IntPtr.Zero;
        try
        {
            hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, proc.Id);
            if (hProc != IntPtr.Zero)
            {
                var buffer = new char[1024];
                uint size = (uint)buffer.Length;
                if (QueryFullProcessImageNameW(hProc, 0, buffer, ref size) && size > 0)
                    return new string(buffer, 0, (int)size);
            }
        }
        catch
        {
            // Ignore
        }
        finally
        {
            if (hProc != IntPtr.Zero)
                CloseHandle(hProc);
        }

        try
        {
            return proc.MainModule?.FileName;
        }
        catch
        {
            return null;
        }
    }

    public static string DescribeProcess(string processName, string? exePath, string? companyName)
    {
        if (KnownProcessDescriptions.TryGetValue(processName, out var known))
            return known;

        if (!string.IsNullOrWhiteSpace(companyName))
            return $"Издатель: {companyName.Trim()}";

        if (!string.IsNullOrWhiteSpace(exePath))
        {
            var dir = Path.GetDirectoryName(exePath);
            if (!string.IsNullOrWhiteSpace(dir))
                return $"Запущен из папки: {dir}";
        }

        return "Сторонний процесс (путь скрыт правами системы — запустите от Администратора для деталей).";
    }

    public static bool RevealInExplorer(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        try
        {
            if (File.Exists(path))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"/select,\"{path}\"",
                    UseShellExecute = true
                });
                return true;
            }

            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = dir,
                    UseShellExecute = true
                });
                return true;
            }
        }
        catch
        {
            // Ignore
        }
        return false;
    }

    public static Dictionary<int, List<string>> GetActiveTcpConnectionsByPid()
    {
        var result = new Dictionary<int, List<string>>();
        int bufferSize = 0;

        _ = GetExtendedTcpTable(IntPtr.Zero, ref bufferSize, false, AF_INET, TCP_TABLE_OWNER_PID_ALL, 0);
        if (bufferSize <= 0)
            return result;

        IntPtr tcpTablePtr = Marshal.AllocHGlobal(bufferSize);
        try
        {
            uint ret = GetExtendedTcpTable(tcpTablePtr, ref bufferSize, false, AF_INET, TCP_TABLE_OWNER_PID_ALL, 0);
            if (ret != 0)
                return result;

            int numEntries = Marshal.ReadInt32(tcpTablePtr);
            int rowSize = Marshal.SizeOf<MIB_TCPROW_OWNER_PID>();
            int maxPossible = Math.Max(0, (bufferSize - 4) / rowSize);
            int count = Math.Min(numEntries, maxPossible);

            IntPtr rowPtr = IntPtr.Add(tcpTablePtr, 4);
            for (int i = 0; i < count; i++)
            {
                var row = Marshal.PtrToStructure<MIB_TCPROW_OWNER_PID>(rowPtr);
                rowPtr = IntPtr.Add(rowPtr, rowSize);

                if (row.dwState != MIB_TCP_STATE_ESTAB && row.dwState != MIB_TCP_STATE_SYN_SENT)
                    continue;

                if (row.dwRemoteAddr == 0)
                    continue;

                var ip = new IPAddress(row.dwRemoteAddr);
                if (IPAddress.IsLoopback(ip))
                    continue;

                int port = (int)(((row.dwRemotePort & 0xFF) << 8) | ((row.dwRemotePort >> 8) & 0xFF));
                var endpoint = $"{ip}:{port}";

                if (!result.TryGetValue(row.dwOwningPid, out var list))
                {
                    list = new List<string>();
                    result[row.dwOwningPid] = list;
                }
                if (!list.Contains(endpoint))
                    list.Add(endpoint);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(tcpTablePtr);
        }

        return result;
    }

    public static HashSet<string> GetBlockedExecutablePaths()
    {
        var blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallRules", writable: false);
            if (key is null) return blocked;

            foreach (var valName in key.GetValueNames())
            {
                var ruleStr = Convert.ToString(key.GetValue(valName));
                if (string.IsNullOrEmpty(ruleStr)) continue;
                if (!ruleStr.Contains("Name=CleanWin Block:", StringComparison.OrdinalIgnoreCase)) continue;
                if (!ruleStr.Contains("Active=TRUE", StringComparison.OrdinalIgnoreCase)) continue;

                const string appPrefix = "App=";
                int idx = ruleStr.IndexOf(appPrefix, StringComparison.OrdinalIgnoreCase);
                if (idx < 0) continue;
                int end = ruleStr.IndexOf('|', idx + appPrefix.Length);
                var appPath = end > idx
                    ? ruleStr[(idx + appPrefix.Length)..end]
                    : ruleStr[(idx + appPrefix.Length)..];

                if (!string.IsNullOrWhiteSpace(appPath))
                    blocked.Add(Environment.ExpandEnvironmentVariables(appPath.Trim()));
            }
        }
        catch
        {
            // Ignore if inaccessible
        }
        return blocked;
    }

    public static Task<List<BackgroundAppGroup>> ScanAsync()
    {
        return Task.Run(() =>
        {
            var tcpByPid = GetActiveTcpConnectionsByPid();
            var blockedPaths = GetBlockedExecutablePaths();

            var grouped = new Dictionary<string, (
                string ProcessName,
                string DisplayName,
                string? ExePath,
                string CompanyName,
                List<int> Pids,
                long MemoryBytes,
                bool HasWindow,
                HashSet<string> Endpoints,
                bool IsSystem)>(StringComparer.OrdinalIgnoreCase);

            var processes = Process.GetProcesses();
            foreach (var proc in processes)
            {
                using (proc)
                {
                    if (proc.Id <= 4) continue;

                    string procName;
                    try { procName = proc.ProcessName; }
                    catch { continue; }

                    string? exePath = TryGetExecutablePath(proc);
                    string? description = null;
                    string company = string.Empty;

                    if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                    {
                        try
                        {
                            var fvi = FileVersionInfo.GetVersionInfo(exePath);
                            description = fvi.FileDescription;
                            company = fvi.CompanyName ?? string.Empty;
                        }
                        catch
                        {
                            // Ignore version info errors
                        }
                    }

                    long mem = 0;
                    try { mem = proc.WorkingSet64; } catch { }

                    bool hasWindow = false;
                    try { hasWindow = proc.MainWindowHandle != IntPtr.Zero; } catch { }

                    bool isSystem = ProtectedProcessNames.Contains(procName);
                    if (!isSystem && !string.IsNullOrEmpty(exePath))
                    {
                        var winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                        if (exePath.StartsWith(winDir, StringComparison.OrdinalIgnoreCase) &&
                            !exePath.Contains("OneDrive", StringComparison.OrdinalIgnoreCase))
                        {
                            isSystem = true;
                        }
                    }

                    var key = !string.IsNullOrEmpty(exePath) ? exePath : procName;
                    if (!grouped.TryGetValue(key, out var entry))
                    {
                        var disp = !string.IsNullOrWhiteSpace(description) ? description!.Trim() : procName;
                        entry = (procName, disp, exePath, company, new List<int>(), 0L, false, new HashSet<string>(), isSystem);
                    }

                    entry.Pids.Add(proc.Id);
                    entry.MemoryBytes += mem;
                    if (hasWindow) entry.HasWindow = true;
                    if (tcpByPid.TryGetValue(proc.Id, out var eps))
                    {
                        foreach (var ep in eps)
                            entry.Endpoints.Add(ep);
                    }

                    grouped[key] = entry;
                }
            }

            var sigMap = new System.Collections.Concurrent.ConcurrentDictionary<string, SignatureInfo>(StringComparer.OrdinalIgnoreCase);
            var uniquePaths = grouped.Values
                .Select(v => v.ExePath)
                .Where(p => !string.IsNullOrEmpty(p))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Cast<string>()
                .ToList();

            Parallel.ForEach(uniquePaths, path =>
            {
                sigMap[path] = SignatureEngine.VerifyFile(path);
            });

            var result = new List<BackgroundAppGroup>(grouped.Count);
            foreach (var kv in grouped.Values)
            {
                bool fwBlocked = !string.IsNullOrEmpty(kv.ExePath) && blockedPaths.Contains(kv.ExePath);
                var epsList = kv.Endpoints.Take(5).ToList();
                var epSummary = kv.Endpoints.Count == 0
                    ? "Нет активных внешних соединений"
                    : string.Join(", ", epsList) + (kv.Endpoints.Count > 5 ? $" (+ ещё {kv.Endpoints.Count - 5})" : string.Empty);

                string badge = kv.IsSystem
                    ? "Системный"
                    : kv.HasWindow
                        ? "Открыто окно"
                        : "Скрыт в фоне";

                var sig = (!string.IsNullOrEmpty(kv.ExePath) && sigMap.TryGetValue(kv.ExePath, out var foundSig))
                    ? foundSig
                    : new SignatureInfo(SignatureStatus.Unknown, string.Empty, "Путь к файлу недоступен");

                result.Add(new BackgroundAppGroup
                {
                    ProcessName = kv.ProcessName,
                    DisplayName = kv.DisplayName,
                    ExecutablePath = kv.ExePath,
                    ProcessIds = kv.Pids,
                    MemoryMb = Math.Round(kv.MemoryBytes / (1024.0 * 1024.0), 1),
                    HasVisibleWindow = kv.HasWindow,
                    ActiveTcpConnections = kv.Endpoints.Count,
                    RemoteEndpointsSummary = epSummary,
                    IsFirewallBlocked = fwBlocked,
                    IsProtectedSystem = kv.IsSystem,
                    BadgeText = badge,
                    Publisher = kv.CompanyName,
                    WhatIsThis = DescribeProcess(kv.ProcessName, kv.ExePath, kv.CompanyName),
                    Signature = sig
                });
            }

            return result
                .OrderBy(g => g.IsProtectedSystem)
                .ThenBy(g => g.HasVisibleWindow)
                .ThenByDescending(g => g.MemoryMb)
                .ToList();
        });
    }

    public static (int Killed, List<string> Errors) KillGroup(BackgroundAppGroup group)
    {
        if (group.IsProtectedSystem)
            return (0, [$"Процесс «{group.DisplayName}» защищён как системный."]);

        int killed = 0;
        var errors = new List<string>();
        foreach (var pid in group.ProcessIds)
        {
            try
            {
                using var p = Process.GetProcessById(pid);
                p.Kill(entireProcessTree: true);
                killed++;
            }
            catch (ArgumentException)
            {
                // Already exited
            }
            catch (Exception ex)
            {
                errors.Add($"PID {pid}: {ex.Message}");
            }
        }
        return (killed, errors);
    }

    public static async Task<(bool Success, string Message)> SetFirewallBlockAsync(
        string executablePath, string displayName, bool block)
    {
        if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
            return (false, "Не удалось определить путь к .exe файлу процесса.");

        var ruleName = $"CleanWin Block: {SanitizeRuleName(displayName)} ({Path.GetFileName(executablePath)})";
        var safeExe = executablePath.Replace("\"", string.Empty);

        string args = block
            ? $"advfirewall firewall add rule name=\"{ruleName}\" dir=out action=block program=\"{safeExe}\" enable=yes"
            : $"advfirewall firewall delete rule name=\"{ruleName}\" program=\"{safeExe}\"";

        var psi = new ProcessStartInfo
        {
            FileName = "netsh.exe",
            Arguments = args,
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
        {
            return (true, block
                ? $"Исходящий доступ в сеть заблокирован для {Path.GetFileName(executablePath)}."
                : $"Сетевая блокировка снята для {Path.GetFileName(executablePath)}.");
        }

        var msg = !string.IsNullOrWhiteSpace(errText) ? errText.Trim() : outText.Trim();
        return (false, $"Ошибка Firewall: {msg}");
    }

    private static string SanitizeRuleName(string raw)
    {
        var chars = raw.Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_').ToArray();
        var clean = new string(chars).Trim();
        return string.IsNullOrEmpty(clean) ? "App" : clean;
    }
}
