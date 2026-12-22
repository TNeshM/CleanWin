using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using CleanWin.Models;

namespace CleanWin.Core;

public static class SignatureEngine
{
    private const uint WTD_UI_NONE = 2;
    private const uint WTD_REVOKE_NONE = 0;
    private const uint WTD_CHOICE_FILE = 1;
    private const uint WTD_STATEACTION_VERIFY = 1;
    private const uint WTD_STATEACTION_CLOSE = 2;
    private const uint WTD_REVOCATION_CHECK_NONE = 0x00000010;
    private const uint WTD_CACHE_ONLY_URL_RETRIEVAL = 0x00001000;

    private const int TRUST_E_NOSIGNATURE = unchecked((int)0x800B0100);
    private const int TRUST_E_EXPLICIT_DISTRUST = unchecked((int)0x800B0111);
    private const int TRUST_E_SUBJECT_NOT_TRUSTED = unchecked((int)0x800B0004);
    private const int CRYPT_E_SECURITY_SETTINGS = unchecked((int)0x80092026);
    private const int TRUST_E_BAD_DIGEST = unchecked((int)0x80096010);
    private const int CERT_E_EXPIRED = unchecked((int)0x800B0101);
    private const int CERT_E_UNTRUSTEDROOT = unchecked((int)0x800B0109);

    private static readonly Guid WINTRUST_ACTION_GENERIC_VERIFY_V2 =
        new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    private static readonly ConcurrentDictionary<string, (DateTime LastWriteUtc, SignatureInfo Info)> Cache =
        new(StringComparer.OrdinalIgnoreCase);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WINTRUST_FILE_INFO
    {
        public uint cbStruct;
        public IntPtr pcwszFilePath;
        public IntPtr hFile;
        public IntPtr pgKnownSubject;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WINTRUST_DATA
    {
        public uint cbStruct;
        public IntPtr pPolicyCallbackData;
        public IntPtr pSIPClientData;
        public uint dwUIChoice;
        public uint fdwRevocationChecks;
        public uint dwUnionChoice;
        public IntPtr pFile;
        public uint dwStateAction;
        public IntPtr hWVTStateData;
        public IntPtr pwszURLReference;
        public uint dwProvFlags;
        public uint dwUIContext;
        public IntPtr pSignatureSettings;
    }

    [DllImport("wintrust.dll", ExactSpelling = true, SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int WinVerifyTrust(
        IntPtr hwnd,
        [MarshalAs(UnmanagedType.LPStruct)] Guid pgActionID,
        ref WINTRUST_DATA pWVTData);

    public static SignatureInfo VerifyFile(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return new SignatureInfo(SignatureStatus.Unknown, string.Empty, "Файл недоступен для проверки");

        DateTime lastWrite;
        try
        {
            lastWrite = File.GetLastWriteTimeUtc(filePath);
            if (Cache.TryGetValue(filePath, out var cached) && cached.LastWriteUtc == lastWrite)
                return cached.Info;
        }
        catch
        {
            lastWrite = DateTime.MinValue;
        }

        var info = VerifyFileUncached(filePath);
        if (lastWrite != DateTime.MinValue)
            Cache[filePath] = (lastWrite, info);

        return info;
    }

    private static SignatureInfo VerifyFileUncached(string filePath)
    {
        IntPtr filePathPtr = IntPtr.Zero;
        IntPtr fileInfoPtr = IntPtr.Zero;
        WINTRUST_DATA wtData = default;
        bool stateOpened = false;

        try
        {
            filePathPtr = Marshal.StringToHGlobalUni(filePath);
            var fileInfo = new WINTRUST_FILE_INFO
            {
                cbStruct = (uint)Marshal.SizeOf<WINTRUST_FILE_INFO>(),
                pcwszFilePath = filePathPtr,
                hFile = IntPtr.Zero,
                pgKnownSubject = IntPtr.Zero
            };

            fileInfoPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WINTRUST_FILE_INFO>());
            Marshal.StructureToPtr(fileInfo, fileInfoPtr, false);

            wtData = new WINTRUST_DATA
            {
                cbStruct = (uint)Marshal.SizeOf<WINTRUST_DATA>(),
                dwUIChoice = WTD_UI_NONE,
                fdwRevocationChecks = WTD_REVOKE_NONE,
                dwUnionChoice = WTD_CHOICE_FILE,
                pFile = fileInfoPtr,
                dwStateAction = WTD_STATEACTION_VERIFY,
                dwProvFlags = WTD_REVOCATION_CHECK_NONE | WTD_CACHE_ONLY_URL_RETRIEVAL
            };

            int hr = WinVerifyTrust(new IntPtr(-1), WINTRUST_ACTION_GENERIC_VERIFY_V2, ref wtData);
            stateOpened = true;

            if (hr == 0)
            {
                var signer = ExtractSignerName(filePath);
                var detail = string.IsNullOrEmpty(signer)
                    ? "Цифровая подпись проверена и действительна."
                    : $"Цифровая подпись действительна. Издатель: {signer}";
                return new SignatureInfo(SignatureStatus.Valid, signer, detail);
            }

            if (hr == TRUST_E_NOSIGNATURE)
                return new SignatureInfo(SignatureStatus.Unsigned, string.Empty, "Файл не имеет цифровой подписи.");

            var reason = hr switch
            {
                TRUST_E_BAD_DIGEST => "Файл изменён или повреждён после подписания (BAD_DIGEST).",
                CERT_E_EXPIRED => "Срок действия сертификата подписи истёк (CERT_E_EXPIRED).",
                CERT_E_UNTRUSTEDROOT => "Корневой сертификат подписи не является доверенным (UNTRUSTEDROOT).",
                TRUST_E_EXPLICIT_DISTRUST => "Сертификат явно заблокирован в системе (EXPLICIT_DISTRUST).",
                TRUST_E_SUBJECT_NOT_TRUSTED => "Подпись не прошла проверку доверия.",
                CRYPT_E_SECURITY_SETTINGS => "Проверка заблокирована политикой безопасности.",
                _ => $"Ошибка проверки подписи (0x{hr:X8})."
            };

            var signerInvalid = ExtractSignerName(filePath);
            return new SignatureInfo(SignatureStatus.Invalid, signerInvalid, reason);
        }
        catch (Exception ex)
        {
            return new SignatureInfo(SignatureStatus.Unknown, string.Empty, $"Не удалось проверить подпись: {ex.Message}");
        }
        finally
        {
            if (stateOpened)
            {
                try
                {
                    wtData.dwStateAction = WTD_STATEACTION_CLOSE;
                    _ = WinVerifyTrust(new IntPtr(-1), WINTRUST_ACTION_GENERIC_VERIFY_V2, ref wtData);
                }
                catch
                {
                    // Ignore cleanup errors
                }
            }

            if (fileInfoPtr != IntPtr.Zero) Marshal.FreeHGlobal(fileInfoPtr);
            if (filePathPtr != IntPtr.Zero) Marshal.FreeHGlobal(filePathPtr);
        }
    }

    private static string ExtractSignerName(string filePath)
    {
        try
        {
#pragma warning disable SYSLIB0057
            using var cert = X509Certificate.CreateFromSignedFile(filePath);
#pragma warning restore SYSLIB0057
            return ParseCommonName(cert.Subject);
        }
        catch
        {
            return string.Empty;
        }
    }

    public static string ParseCommonName(string subject)
    {
        if (string.IsNullOrWhiteSpace(subject))
            return string.Empty;

        int idx = subject.IndexOf("CN=", StringComparison.OrdinalIgnoreCase);
        if (idx < 0)
            return subject.Trim();

        int start = idx + 3;
        if (start >= subject.Length)
            return string.Empty;

        if (subject[start] == '"')
        {
            int endQuote = subject.IndexOf('"', start + 1);
            if (endQuote > start + 1)
                return subject[(start + 1)..endQuote].Trim();
        }

        int comma = subject.IndexOf(',', start);
        return (comma > start ? subject[start..comma] : subject[start..]).Trim();
    }

    public static string? ComputeSha256(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return null;

        try
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var hash = SHA256.HashData(stream);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
        catch
        {
            return null;
        }
    }

    public static (bool Ok, string? Hash, string Message) OpenVirusTotalForFile(string? filePath)
    {
        var hash = ComputeSha256(filePath);
        if (string.IsNullOrEmpty(hash))
            return (false, null, "Не удалось прочитать файл для расчёта SHA-256.");

        try
        {
            var url = $"https://www.virustotal.com/gui/file/{hash}";
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
            return (true, hash, $"Открыта проверка VirusTotal по SHA-256: {hash[..16]}...");
        }
        catch (Exception ex)
        {
            return (false, hash, $"Не удалось открыть браузер: {ex.Message}");
        }
    }
}
