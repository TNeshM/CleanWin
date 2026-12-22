using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace CleanWin.Core;

public static class DnsResolveEngine
{
    private static readonly ConcurrentDictionary<string, string> HostCache = new(StringComparer.Ordinal);

    public static async Task ResolveIpsAsync(IEnumerable<string> ipAddresses, int timeoutMs = 1200)
    {
        var unique = ipAddresses
            .Where(ip => !string.IsNullOrWhiteSpace(ip) && !HostCache.ContainsKey(ip))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (unique.Count == 0)
            return;

        using var sem = new SemaphoreSlim(10);
        var tasks = unique.Select(async ip =>
        {
            await sem.WaitAsync().ConfigureAwait(false);
            try
            {
                var host = await ResolveSingleAsync(ip, timeoutMs).ConfigureAwait(false);
                HostCache[ip] = host ?? string.Empty;
            }
            finally
            {
                sem.Release();
            }
        });

        await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    public static string FormatEndpoint(string ipPort)
    {
        int colon = ipPort.LastIndexOf(':');
        var ip = colon > 0 ? ipPort[..colon] : ipPort;
        if (HostCache.TryGetValue(ip, out var host) && !string.IsNullOrWhiteSpace(host))
            return $"{host} ({ipPort})";
        return ipPort;
    }

    public static string FormatEndpointsSummary(string rawSummary)
    {
        if (string.IsNullOrWhiteSpace(rawSummary) || rawSummary.StartsWith("Нет ", StringComparison.Ordinal))
            return rawSummary;

        string suffix = string.Empty;
        int extraIdx = rawSummary.IndexOf(" (+ ещё", StringComparison.Ordinal);
        var mainPart = rawSummary;
        if (extraIdx > 0)
        {
            mainPart = rawSummary[..extraIdx];
            suffix = rawSummary[extraIdx..];
        }

        var parts = mainPart.Split(", ", StringSplitOptions.RemoveEmptyEntries)
            .Select(FormatEndpoint);
        return string.Join(", ", parts) + suffix;
    }

    public static IEnumerable<string> ExtractIpsFromSummary(string rawSummary)
    {
        if (string.IsNullOrWhiteSpace(rawSummary) || rawSummary.StartsWith("Нет ", StringComparison.Ordinal))
            yield break;

        int extraIdx = rawSummary.IndexOf(" (+ ещё", StringComparison.Ordinal);
        var mainPart = extraIdx > 0 ? rawSummary[..extraIdx] : rawSummary;

        foreach (var token in mainPart.Split(", ", StringSplitOptions.RemoveEmptyEntries))
        {
            int colon = token.LastIndexOf(':');
            if (colon > 0)
                yield return token[..colon].Trim();
        }
    }

    private static async Task<string?> ResolveSingleAsync(string ip, int timeoutMs)
    {
        try
        {
            if (!IPAddress.TryParse(ip, out var addr))
                return null;

            var lookupTask = Dns.GetHostEntryAsync(addr);
            var completed = await Task.WhenAny(lookupTask, Task.Delay(timeoutMs)).ConfigureAwait(false);
            if (completed != lookupTask)
                return null;

            var entry = await lookupTask.ConfigureAwait(false);
            var name = entry.HostName;
            if (string.IsNullOrWhiteSpace(name) || string.Equals(name, ip, StringComparison.Ordinal))
                return null;

            return name.TrimEnd('.');
        }
        catch
        {
            return null;
        }
    }
}
