using System;
using System.Runtime.InteropServices;

namespace CleanWin.Core;

public sealed record ServiceState(bool Exists, uint StartType, bool IsRunning, string? Error);

public static class ServiceEngine
{
    private const uint SC_MANAGER_CONNECT = 0x0001;
    private const uint SERVICE_QUERY_CONFIG = 0x0001;
    private const uint SERVICE_CHANGE_CONFIG = 0x0002;
    private const uint SERVICE_QUERY_STATUS = 0x0004;
    private const uint SERVICE_STOP = 0x0020;

    private const uint SERVICE_NO_CHANGE = 0xFFFFFFFF;
    private const uint SERVICE_CONTROL_STOP = 0x00000001;
    private const uint SERVICE_RUNNING = 0x00000004;
    private const uint SC_STATUS_PROCESS_INFO = 0;

    private const int ERROR_SERVICE_DOES_NOT_EXIST = 1060;
    private const int ERROR_INSUFFICIENT_BUFFER = 122;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct QUERY_SERVICE_CONFIG
    {
        public uint dwServiceType;
        public uint dwStartType;
        public uint dwErrorControl;
        public IntPtr lpBinaryPathName;
        public IntPtr lpLoadOrderGroup;
        public uint dwTagId;
        public IntPtr lpDependencies;
        public IntPtr lpServiceStartName;
        public IntPtr lpDisplayName;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SERVICE_STATUS_PROCESS
    {
        public uint dwServiceType;
        public uint dwCurrentState;
        public uint dwControlsAccepted;
        public uint dwWin32ExitCode;
        public uint dwServiceSpecificExitCode;
        public uint dwCheckPoint;
        public uint dwWaitHint;
        public uint dwProcessId;
        public uint dwServiceFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SERVICE_STATUS
    {
        public uint dwServiceType;
        public uint dwCurrentState;
        public uint dwControlsAccepted;
        public uint dwWin32ExitCode;
        public uint dwServiceSpecificExitCode;
        public uint dwCheckPoint;
        public uint dwWaitHint;
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenSCManagerW(string? lpMachineName, string? lpDatabaseName, uint dwDesiredAccess);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenServiceW(IntPtr hSCManager, string lpServiceName, uint dwDesiredAccess);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool QueryServiceConfigW(IntPtr hService, IntPtr lpServiceConfig, uint cbBufSize, out uint pcbBytesNeeded);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool QueryServiceStatusEx(IntPtr hService, uint InfoLevel, IntPtr lpBuffer, uint cbBufSize, out uint pcbBytesNeeded);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool ChangeServiceConfigW(
        IntPtr hService,
        uint dwServiceType,
        uint dwStartType,
        uint dwErrorControl,
        string? lpBinaryPathName,
        string? lpLoadOrderGroup,
        IntPtr lpdwTagId,
        string? lpDependencies,
        string? lpServiceStartName,
        string? lpPassword,
        string? lpDisplayName);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool ControlService(IntPtr hService, uint dwControl, out SERVICE_STATUS lpServiceStatus);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CloseServiceHandle(IntPtr hSCObject);

    public static ServiceState QueryService(string serviceName)
    {
        IntPtr scm = IntPtr.Zero;
        IntPtr svc = IntPtr.Zero;
        IntPtr cfgBuf = IntPtr.Zero;
        IntPtr statBuf = IntPtr.Zero;

        try
        {
            scm = OpenSCManagerW(null, null, SC_MANAGER_CONNECT);
            if (scm == IntPtr.Zero)
            {
                int err = Marshal.GetLastWin32Error();
                return new ServiceState(false, 0, false, $"OpenSCManager error {err}");
            }

            svc = OpenServiceW(scm, serviceName, SERVICE_QUERY_CONFIG | SERVICE_QUERY_STATUS);
            if (svc == IntPtr.Zero)
            {
                int err = Marshal.GetLastWin32Error();
                if (err == ERROR_SERVICE_DOES_NOT_EXIST)
                    return new ServiceState(false, 0, false, null);
                return new ServiceState(false, 0, false, $"OpenService error {err}");
            }

            QueryServiceConfigW(svc, IntPtr.Zero, 0, out uint bytesNeeded);
            int firstErr = Marshal.GetLastWin32Error();
            if (firstErr != ERROR_INSUFFICIENT_BUFFER && bytesNeeded == 0)
                return new ServiceState(true, 0, false, $"QueryServiceConfig size error {firstErr}");

            cfgBuf = Marshal.AllocHGlobal((int)bytesNeeded);
            if (!QueryServiceConfigW(svc, cfgBuf, bytesNeeded, out _))
            {
                int err = Marshal.GetLastWin32Error();
                return new ServiceState(true, 0, false, $"QueryServiceConfig error {err}");
            }

            var cfg = Marshal.PtrToStructure<QUERY_SERVICE_CONFIG>(cfgBuf);

            int statSize = Marshal.SizeOf<SERVICE_STATUS_PROCESS>();
            statBuf = Marshal.AllocHGlobal(statSize);
            bool running = false;
            if (QueryServiceStatusEx(svc, SC_STATUS_PROCESS_INFO, statBuf, (uint)statSize, out _))
            {
                var st = Marshal.PtrToStructure<SERVICE_STATUS_PROCESS>(statBuf);
                running = st.dwCurrentState == SERVICE_RUNNING;
            }

            return new ServiceState(true, cfg.dwStartType, running, null);
        }
        finally
        {
            if (statBuf != IntPtr.Zero) Marshal.FreeHGlobal(statBuf);
            if (cfgBuf != IntPtr.Zero) Marshal.FreeHGlobal(cfgBuf);
            if (svc != IntPtr.Zero) CloseServiceHandle(svc);
            if (scm != IntPtr.Zero) CloseServiceHandle(scm);
        }
    }

    public static void ConfigureService(string serviceName, uint startType, bool stopIfRunning)
    {
        IntPtr scm = IntPtr.Zero;
        IntPtr svc = IntPtr.Zero;

        try
        {
            scm = OpenSCManagerW(null, null, SC_MANAGER_CONNECT);
            if (scm == IntPtr.Zero)
                throw new InvalidOperationException($"Не удалось открыть диспетчер служб (код {Marshal.GetLastWin32Error()}).");

            uint access = SERVICE_CHANGE_CONFIG | (stopIfRunning ? SERVICE_STOP : 0);
            svc = OpenServiceW(scm, serviceName, access);
            if (svc == IntPtr.Zero)
            {
                int err = Marshal.GetLastWin32Error();
                if (err == ERROR_SERVICE_DOES_NOT_EXIST)
                    return; // Service not installed on this Windows edition
                throw new InvalidOperationException($"Не удалось открыть службу {serviceName} (код {err}).");
            }

            if (!ChangeServiceConfigW(
                    svc,
                    SERVICE_NO_CHANGE,
                    startType,
                    SERVICE_NO_CHANGE,
                    null, null, IntPtr.Zero, null, null, null, null))
            {
                throw new InvalidOperationException($"Не удалось изменить тип запуска службы {serviceName} (код {Marshal.GetLastWin32Error()}).");
            }

            if (stopIfRunning)
            {
                ControlService(svc, SERVICE_CONTROL_STOP, out _);
            }
        }
        finally
        {
            if (svc != IntPtr.Zero) CloseServiceHandle(svc);
            if (scm != IntPtr.Zero) CloseServiceHandle(scm);
        }
    }
}
