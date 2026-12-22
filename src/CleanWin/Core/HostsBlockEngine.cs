using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CleanWin.Core;

public static partial class HostsBlockEngine
{
    public static string DefaultHostsPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "drivers", "etc", "hosts");

    private static string BeginMarker(string blockId) => $"# >>> CleanWin:{blockId}";
    private static string EndMarker(string blockId) => $"# <<< CleanWin:{blockId}";

    [GeneratedRegex(@"^(?=.{1,253}$)(?:[a-zA-Z0-9](?:[a-zA-Z0-9\-]{0,61}[a-zA-Z0-9])?\.)+[a-zA-Z]{2,63}$")]
    private static partial Regex ValidDomainRegex();

    public static bool IsBlockPresent(string blockId, string? hostsPath = null)
    {
        var path = hostsPath ?? DefaultHostsPath;
        if (!File.Exists(path))
            return false;

        try
        {
            var text = File.ReadAllText(path, Encoding.UTF8);
            return text.Contains(BeginMarker(blockId), StringComparison.Ordinal)
                   && text.Contains(EndMarker(blockId), StringComparison.Ordinal);
        }
        catch
        {
            return false;
        }
    }

    public static string? ExtractBlockContent(string blockId, string? hostsPath = null)
    {
        var path = hostsPath ?? DefaultHostsPath;
        if (!File.Exists(path))
            return null;

        var lines = File.ReadAllLines(path, Encoding.UTF8);
        var begin = BeginMarker(blockId);
        var end = EndMarker(blockId);
        int startIdx = -1;
        int endIdx = -1;

        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Trim() == begin) startIdx = i;
            else if (startIdx >= 0 && lines[i].Trim() == end) { endIdx = i; break; }
        }

        if (startIdx < 0 || endIdx <= startIdx)
            return null;

        return string.Join(Environment.NewLine, lines.Skip(startIdx).Take(endIdx - startIdx + 1));
    }

    public static void ApplyBlock(string blockId, IReadOnlyList<string> domains, string? hostsPath = null)
    {
        var path = hostsPath ?? DefaultHostsPath;
        var cleanDomains = domains
            .Select(d => d.Trim().ToLowerInvariant())
            .Where(IsValidDomain)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var sb = new StringBuilder();
        sb.AppendLine(BeginMarker(blockId));
        foreach (var d in cleanDomains)
            sb.AppendLine($"0.0.0.0 {d}");
        sb.Append(EndMarker(blockId));

        WriteBlockRaw(blockId, sb.ToString(), path);
    }

    public static void WriteBlockRaw(string blockId, string rawBlockWithMarkers, string? hostsPath = null)
    {
        var path = hostsPath ?? DefaultHostsPath;
        EnsureWritable(path);

        var existingLines = File.Exists(path)
            ? File.ReadAllLines(path, Encoding.UTF8).ToList()
            : new List<string>();

        var stripped = RemoveBlockFromLines(existingLines, blockId);
        if (stripped.Count > 0 && !string.IsNullOrWhiteSpace(stripped[^1]))
            stripped.Add(string.Empty);

        stripped.AddRange(rawBlockWithMarkers.Replace("\r\n", "\n").Split('\n'));
        File.WriteAllLines(path, stripped, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    public static void RemoveBlock(string blockId, string? hostsPath = null)
    {
        var path = hostsPath ?? DefaultHostsPath;
        if (!File.Exists(path))
            return;

        EnsureWritable(path);
        var existingLines = File.ReadAllLines(path, Encoding.UTF8).ToList();
        var stripped = RemoveBlockFromLines(existingLines, blockId);

        while (stripped.Count > 0 && string.IsNullOrWhiteSpace(stripped[^1]))
            stripped.RemoveAt(stripped.Count - 1);

        File.WriteAllLines(path, stripped, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    public static List<string> ParseHostsFormat(string rawContent)
    {
        var result = new List<string>();
        var lines = rawContent.Replace("\r\n", "\n").Split('\n');

        foreach (var rawLine in lines)
        {
            var line = rawLine;
            int commentIdx = line.IndexOf('#');
            if (commentIdx >= 0)
                line = line[..commentIdx];

            line = line.Trim();
            if (string.IsNullOrEmpty(line))
                continue;

            string candidate;
            if (line.StartsWith("0.0.0.0 ", StringComparison.Ordinal) ||
                line.StartsWith("0.0.0.0\t", StringComparison.Ordinal))
            {
                candidate = line[7..].Trim();
            }
            else if (line.StartsWith("127.0.0.1 ", StringComparison.Ordinal) ||
                     line.StartsWith("127.0.0.1\t", StringComparison.Ordinal))
            {
                candidate = line[9..].Trim();
            }
            else if (line.StartsWith("||", StringComparison.Ordinal) && line.EndsWith('^'))
            {
                // AdGuard DNS filter syntax: ||example.com^
                candidate = line[2..^1].Trim();
            }
            else
            {
                continue;
            }

            if (candidate.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                candidate.Equals("localhost.localdomain", StringComparison.OrdinalIgnoreCase) ||
                candidate.Equals("broadcasthost", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (IsValidDomain(candidate))
                result.Add(candidate.ToLowerInvariant());
        }

        return result.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static async Task<List<string>> DownloadBlocklistDomainsAsync(string url, int maxDomains = 50000)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("CleanWin/1.0");
        var text = await client.GetStringAsync(url).ConfigureAwait(false);
        var parsed = ParseHostsFormat(text);
        if (parsed.Count > maxDomains)
            parsed = parsed.Take(maxDomains).ToList();
        return parsed;
    }

    public static bool IsValidDomain(string domain)
    {
        if (string.IsNullOrWhiteSpace(domain))
            return false;
        return ValidDomainRegex().IsMatch(domain);
    }

    private static List<string> RemoveBlockFromLines(List<string> lines, string blockId)
    {
        var begin = BeginMarker(blockId);
        var end = EndMarker(blockId);
        var result = new List<string>(lines.Count);
        bool inside = false;

        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (!inside && trimmed == begin)
            {
                inside = true;
                continue;
            }
            if (inside)
            {
                if (trimmed == end)
                    inside = false;
                continue;
            }
            result.Add(line);
        }

        return result;
    }

    private static void EnsureWritable(string path)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        if (File.Exists(path))
        {
            var attrs = File.GetAttributes(path);
            if ((attrs & FileAttributes.ReadOnly) != 0)
                File.SetAttributes(path, attrs & ~FileAttributes.ReadOnly);
        }
    }
}
