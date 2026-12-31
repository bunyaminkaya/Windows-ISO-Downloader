using System;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace WindowsISODownloader;

/// <summary>Public Windows media catalog. Feature release, architecture and product are checked separately from the OS servicing build.</summary>
internal static class WindowsMediaCatalog
{
    internal sealed record Release(string Version, int EditionId);
    internal static string[] Architectures(string product) => product switch
    {
        "Windows 11" => new[] { "x64", "arm64" },
        "Windows 10" => new[] { "x64", "x86" },
        _ => Array.Empty<string>()
    };
    internal static bool SupportsArchitecture(string product, string architecture) =>
        Array.Exists(Architectures(product), a => a.Equals(architecture, StringComparison.OrdinalIgnoreCase));

    internal static string OfficialPage(string product, string arch)
    {
        if (!SupportsArchitecture(product, arch)) throw new ArgumentException(UiText.T("Error_3c7685b92c84"));
        return product == "Windows 10" ? "windows10iso" :
            arch.Equals("arm64", StringComparison.OrdinalIgnoreCase) ? "windows11arm64" : "windows11";
    }

    internal static Release ParseOfficialPage(string product, string architecture, string pageHtml)
    {
        OfficialPage(product, architecture);
        string html = WebUtility.HtmlDecode(pageHtml);
        var version = Regex.Match(html, @"Version\s+(\d{2}H[12])\b", RegexOptions.IgnoreCase);
        if (!version.Success) throw new IOException(UiText.T("Text_a56ef00cb485"));
        string option = product == "Windows 10" ? @"Windows\s+10\s*\(multi-edition\s+ISO\)" :
            architecture.Equals("arm64", StringComparison.OrdinalIgnoreCase)
            ? @"Windows\s+11\s*\(multi-edition\s+ISO\s+for\s+Arm64\)"
            : @"Windows\s+11\s*\(multi-edition\s+ISO\s+for\s+x64\s+devices\)";
        var matches = Regex.Matches(html, @"<option\b[^>]*\bvalue\s*=\s*[""'](\d+)[""'][^>]*>\s*" + option + @"\s*</option>", RegexOptions.IgnoreCase);
        if (matches.Count != 1 || !int.TryParse(matches[0].Groups[1].Value, out var id) || id <= 0)
            throw new IOException(UiText.T("Text_918c4a7d9a47"));
        return new Release(version.Groups[1].Value.ToUpperInvariant(), id);
    }

    internal static bool IsMicrosoftIsoUrl(Uri uri) =>
        uri.IsAbsoluteUri && uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && string.IsNullOrEmpty(uri.UserInfo) &&
        (uri.Host.Equals("microsoft.com", StringComparison.OrdinalIgnoreCase) || uri.Host.EndsWith(".microsoft.com", StringComparison.OrdinalIgnoreCase)) &&
        uri.AbsolutePath.EndsWith(".iso", StringComparison.OrdinalIgnoreCase);

    // Only a simple ISO basename is suitable for diagnostic output. Never
    // include the signed query, URL, credentials, or arbitrary response text.
    internal static string SafeMediaName(Uri uri)
    {
        if (!IsMicrosoftIsoUrl(uri)) return "unknown.iso";
        var name = Uri.UnescapeDataString(Path.GetFileName(uri.AbsolutePath));
        return Regex.IsMatch(name, @"^[A-Za-z0-9_.-]{1,180}\.iso$", RegexOptions.IgnoreCase) ? name : "unknown.iso";
    }

    internal static bool MatchesRelease(Uri uri, string product, string release, string architecture)
    {
        if (!IsMicrosoftIsoUrl(uri) || !SupportsArchitecture(product, architecture)) return false;
        var expected = Regex.Match(release, @"\b\d{2}H[12]\b", RegexOptions.IgnoreCase).Value;
        if (expected.Length == 0) return false;
        var filename = Uri.UnescapeDataString(Path.GetFileName(uri.AbsolutePath));
        var version = Regex.Match(filename, @"(?<![A-Za-z0-9])\d{2}H[12](?![A-Za-z0-9])", RegexOptions.IgnoreCase).Value;
        if (version.Length != 0)
        {
            if (!version.Equals(expected, StringComparison.OrdinalIgnoreCase)) return false;
        }
        else
        {
            // Microsoft's new Windows11_Client_<arch>_<locale>_<build>_<revision>.iso names
            // do not contain 26H2. Verify the OS build family, not the cumulative update revision.
            string build = (product, expected.ToUpperInvariant()) switch
            {
                ("Windows 11", "26H2") => "26300",
                ("Windows 11", "25H2") => "26200",
                ("Windows 11", "24H2") => "26100",
                ("Windows 11", "26H1") => "28000",
                ("Windows 10", "22H2") => "19045",
                _ => ""
            };
            if (build.Length == 0 || !Regex.IsMatch(filename, @"(?:^|[_-])" + build + @"[_.-]\d+\.iso$", RegexOptions.IgnoreCase)) return false;
        }
        var productNumber = product == "Windows 11" ? "11" : "10";
        if (!Regex.IsMatch(filename, @"^(?:Win(?:dows)?[_ -]?)" + productNumber + @"(?![0-9])", RegexOptions.IgnoreCase)) return false;
        string archPattern = architecture.Equals("x86", StringComparison.OrdinalIgnoreCase) ? "(?:x86|x32)" : Regex.Escape(architecture);
        return Regex.IsMatch(filename, @"(?<![A-Za-z0-9])" + archPattern + @"(?:v\d+)?(?![A-Za-z0-9])", RegexOptions.IgnoreCase);
    }
}

// An explicit provider refusal is not a damaged ISO or a transient file I/O error.
// Do not classify it as IOException: the transfer engine would retry it.
internal sealed class MicrosoftLinkRejectedException(string code, DateTimeOffset? retryAfter = null)
    : InvalidOperationException("Microsoft ISO link request rejected (" + code + ").")
{
    internal string Code { get; } = code;
    internal DateTimeOffset? RetryAfter { get; } = retryAfter;

    // Inspect known indications only; never echo the provider's raw response.
    internal static string? Detect(string response)
    {
        if (response.Contains("Sentinel marked this request as rejected", StringComparison.OrdinalIgnoreCase)) return "Sentinel";
        if (response.Contains("715-123130", StringComparison.OrdinalIgnoreCase)) return "715-123130";
        if (Regex.IsMatch(response, @"(?i)(?:HTTP(?: status)?[ :]+403\b|\(403\)\s*Forbidden)")) return "HTTP 403";
        if (Regex.IsMatch(response, @"(?i)(?:HTTP(?: status)?[ :]+429\b|\(429\)\s*Too Many Requests)")) return "HTTP 429";
        return null;
    }
}

// One link-generation operation at a time, independent of the two-file
// transfer queue. An explicit refusal stops subsequent generation attempts
// for a local cooldown; never evade or automatically retry provider denial.
internal sealed class MicrosoftLinkRequestGate
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Func<DateTimeOffset> _now;
    internal static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(10);
    private DateTimeOffset _retryAfter;
    private string _code = "Microsoft";
    internal MicrosoftLinkRequestGate(Func<DateTimeOffset>? now = null) => _now = now ?? (() => DateTimeOffset.UtcNow);
    internal async Task<Uri> RunAsync(Func<CancellationToken, Task<Uri>> resolve, CancellationToken token)
    {
        await _gate.WaitAsync(token);
        try
        {
            token.ThrowIfCancellationRequested();
            if (_now() < _retryAfter) throw new MicrosoftLinkRejectedException(_code, _retryAfter);
            try { return await resolve(token); }
            catch (MicrosoftLinkRejectedException ex)
            {
                _code = ex.Code;
                _retryAfter = _now() + Cooldown;
                throw new MicrosoftLinkRejectedException(_code, _retryAfter);
            }
        }
        finally { _gate.Release(); }
    }
}
