using System.Text.Json;
namespace WindowsISODownloader;
internal sealed record AvailableUpdate(string Tag, Version Version, Uri Page, Uri Package, long Size, string? Sha256, Uri? Checksums,
    string Architecture, string AssetName, Uri? Signature);
internal static class UpdateMetadata
{
    internal const string Repository = "bunyaminkaya/Windows-ISO-Downloader";
    internal static string[] PackageNames(string architecture, Version version)
    {
        if (architecture is not ("x64" or "arm64")) throw new ArgumentException("Unsupported update architecture.");
        return new[] {
            "Windows-ISO-Downloader-win-"+architecture+".zip",
            "Windows-ISO-Downloader-V"+version.ToString(3)+"-Windows-"+architecture+".zip",
            "Windows-ISO-Downloader-win-"+architecture+"-IMZALI.zip",
            "Windows-ISO-Downloader-V"+version.ToString(3)+"-Windows-"+architecture+"-IMZALI.zip"
        };
    }
    internal static Version ParseTag(string tag)
    {
        if (tag.Length < 2 || tag[0] != 'v' || !Version.TryParse(tag[1..], out var v) ||
            v.Build < 0 || v.Revision != -1 || tag != "v"+v.ToString(3))
            throw new ArgumentException("Invalid stable version tag.");
        return v;
    }
    private static Uri ExactAssetUrl(JsonElement asset, string tag, string name)
    {
        var url = new Uri(asset.GetProperty("browser_download_url").GetString()!);
        if (!DownloadSafety.IsAllowed(url,url) || url.Host != "github.com" || url.Query.Length != 0 || url.Fragment.Length != 0 ||
            url.AbsolutePath != "/"+Repository+"/releases/download/"+Uri.EscapeDataString(tag)+"/"+Uri.EscapeDataString(name))
            throw new ArgumentException(UiText.T("Error_f17601483005"));
        return url;
    }
    internal static AvailableUpdate? Parse(JsonElement release, string architecture, Version current, bool preferDetachedSignature=false)
    {
        if (release.GetProperty("draft").GetBoolean() || release.GetProperty("prerelease").GetBoolean()) return null;
        var tag = release.GetProperty("tag_name").GetString()!;
        var version = ParseTag(tag);
        if (version <= current) return null;
        var page = new Uri(release.GetProperty("html_url").GetString()!);
        if (page.Scheme != "https" || page.Host != "github.com" || page.UserInfo.Length != 0 || page.Port != 443 ||
            page.Query.Length != 0 || page.Fragment.Length != 0 ||
            page.AbsolutePath != "/"+Repository+"/releases/tag/"+Uri.EscapeDataString(tag))
            throw new ArgumentException(UiText.T("Error_8957b3703ab6"));
        var assets = release.GetProperty("assets").EnumerateArray().ToArray();
        JsonElement Find(string name)
        {
            var matches = assets.Where(x => string.Equals(x.GetProperty("name").GetString(), name, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length > 1) throw new ArgumentException("Duplicate release asset.");
            return matches.Length == 1 ? matches[0] : default;
        }
        var candidates = PackageNames(architecture,version).Select(Find).Where(x=>x.ValueKind!=JsonValueKind.Undefined).ToArray();
        var package=preferDetachedSignature
            ? candidates.FirstOrDefault(x=>Find(x.GetProperty("name").GetString()!+".sig").ValueKind!=JsonValueKind.Undefined)
            : default;
        if (package.ValueKind==JsonValueKind.Undefined) package=candidates.FirstOrDefault();
        if (package.ValueKind == JsonValueKind.Undefined) throw new ArgumentException(UiText.T("Error_4e27a202225e"));
        string name = package.GetProperty("name").GetString()!;
        Uri url = ExactAssetUrl(package,tag,name);
        long size = package.GetProperty("size").GetInt64();
        if (size < 1_000_000 || size > 300_000_000) throw new ArgumentException(UiText.T("Error_3cc539f1879f"));
        string? digest = package.TryGetProperty("digest",out var d) ? DownloadSafety.ParseSha256(d.GetString()) : null;
        var checksum = Find("SHA256SUMS.txt");
        Uri? checksums = checksum.ValueKind == JsonValueKind.Undefined ? null : ExactAssetUrl(checksum,tag,checksum.GetProperty("name").GetString()!);
        var signature = Find(name+".sig");
        Uri? sig = signature.ValueKind == JsonValueKind.Undefined ? null : ExactAssetUrl(signature,tag,signature.GetProperty("name").GetString()!);
        return new(tag,version,page,url,size,digest,checksums,architecture,name,sig);
    }
    internal static string ReadChecksum(string text,string file) =>
        TryReadChecksum(text,file) ?? throw new ArgumentException(UiText.T("Error_43051911cf9c"));

    internal static string? TryReadChecksum(string text,string file)
    {
        var matches = new List<string>();
        foreach (var line in text.Split('\n'))
        {
            var parts = line.Trim().Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2 && parts[1].TrimStart('*') == file)
                matches.Add(DownloadSafety.ParseSha256(parts[0]) ?? throw new ArgumentException("Missing SHA-256."));
        }
        if (matches.Count > 1) throw new ArgumentException(UiText.T("Error_43051911cf9c"));
        return matches.Count == 1 ? matches[0] : null;
    }
}
