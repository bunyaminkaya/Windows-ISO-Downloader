using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace WindowsISODownloader;

// The public Latest release link is not a REST API request. Use exact published
// asset URLs after validating its redirect; never scrape HTML or embed a token.
internal static class UpdateDiscovery
{
    private const string Root = "https://github.com/" + UpdateMetadata.Repository + "/releases/";
    private const string TagPath = "/" + UpdateMetadata.Repository + "/releases/tag/";
    internal static readonly Uri Latest = new(Root + "latest");
    private static readonly Uri Api = new("https://api.github.com/repos/" + UpdateMetadata.Repository + "/releases/latest");

    internal sealed class Unavailable(string resourceKey) : IOException(resourceKey)
    {
        internal string ResourceKey { get; } = resourceKey;
    }

    private static bool Redirect(HttpStatusCode status) => (int)status is 301 or 302 or 303 or 307 or 308;

    private static void RequireSuccess(HttpResponseMessage response)
    {
        if ((int)response.StatusCode is 403 or 429)
            throw new Unavailable("UpdateRateLimited");
        response.EnsureSuccessStatusCode();
    }

    internal static async Task<AvailableUpdate?> CheckAsync(HttpClient client, string architecture,
        Version current, UpdatePublicKey key, CancellationToken token)
    {
        // Also bound reads after headers; do not repeatedly retry rate limits.
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(45));
        token = deadline.Token;
        _ = UpdateMetadata.PackageNames(architecture, current); // Reject unsupported architecture.
        using var request = new HttpRequestMessage(HttpMethod.Get, Latest);
        request.Headers.UserAgent.ParseAdd("WindowsISODownloader/" + RuntimeInfo.Version);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        if (!Redirect(response.StatusCode))
        {
            // Some proxies/servers return the rendered page (200) rather than a
            // redirect. One REST lookup is a compatibility fallback only.
            RequireSuccess(response);
            return await CheckApiAsync(client, architecture, current, key, token);
        }

        var location = response.Headers.Location ?? throw new Unavailable("UpdateInvalidRelease");
        var page = location.IsAbsoluteUri ? location : new Uri(Latest, location);
        if (page.Scheme != "https" || page.Host != "github.com" || page.Port != 443 ||
            page.UserInfo.Length != 0 || page.Query.Length != 0 || page.Fragment.Length != 0 ||
            !page.AbsolutePath.StartsWith(TagPath, StringComparison.Ordinal))
            throw new Unavailable("UpdateInvalidRelease");
        var tag = page.AbsolutePath[TagPath.Length..];
        Version version;
        try { version = UpdateMetadata.ParseTag(tag); }
        catch (ArgumentException) { throw new Unavailable("UpdateInvalidRelease"); }

        // Same or older stable version is a successful check, not an update.
        // Never allow same-version or downgrade installation.
        if (version <= current) return null;

        Uri Asset(string name) => new(Root + "download/" + tag + "/" + Uri.EscapeDataString(name));
        var checksums = Asset("SHA256SUMS.txt");
        var manifest = await ReadTextAsync(client, checksums, 65_536, false, token)
            ?? throw new Unavailable("UpdateInvalidRelease");
        foreach (string name in UpdateMetadata.PackageNames(architecture, version))
        {
            var hash = UpdateMetadata.TryReadChecksum(manifest, name);
            if (hash == null) continue;
            Uri package = Asset(name);
            Uri? signature = key.IsConfigured ? Asset(name + ".sig") : null;
            string? signatureText = signature == null ? null :
                await ReadTextAsync(client, signature, 4096, true, token);
            if (key.IsConfigured && signatureText == null) continue;

            // Fetch headers only, with a one-byte range. A server ignoring the
            // range is permitted, but no package body is read during discovery.
            using var probe = await DownloadSafety.OpenAsync(client, package, token, 0, end: 0);
            RequireSuccess(probe);
            long size = PackageSize(probe);
            var spec = new UpdatePackageSpec(tag, architecture, name, size, hash, signatureText?.Trim());
            spec.Validate(current, architecture);
            if (key.IsConfigured) key.Verify(spec);
            return new AvailableUpdate(tag, version, page, package, size, hash, checksums,
                architecture, name, signature);
        }
        throw new Unavailable(key.IsConfigured ? "UpdateSignatureRequired" : "Error_4e27a202225e");
    }

    private static long PackageSize(HttpResponseMessage response)
    {
        var headers = response.Content.Headers;
        if (headers.ContentEncoding.Any(x => !x.Equals("identity", StringComparison.OrdinalIgnoreCase)))
            throw new Unavailable("UpdateInvalidRelease");
        long? size;
        if (response.StatusCode == HttpStatusCode.PartialContent)
        {
            var range = headers.ContentRange;
            if (range == null || range.Unit != "bytes" || range.From != 0 || range.To != 0 ||
                (headers.ContentLength.HasValue && headers.ContentLength != 1))
                throw new Unavailable("UpdateInvalidRelease");
            size = range.Length;
        }
        else if (response.StatusCode == HttpStatusCode.OK) size = headers.ContentLength;
        else throw new Unavailable("UpdateInvalidRelease");
        if (size is not (>= 1_000_000 and <= 300_000_000))
            throw new Unavailable("UpdateInvalidRelease");
        return size.Value;
    }

    private static async Task<AvailableUpdate?> CheckApiAsync(HttpClient client, string architecture,
        Version current, UpdatePublicKey key, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Api);
        request.Headers.UserAgent.ParseAdd("WindowsISODownloader/" + RuntimeInfo.Version);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        RequireSuccess(response);
        using var json = JsonDocument.Parse(await ReadBoundedAsync(response, 1_048_576, token));
        var release = UpdateMetadata.Parse(json.RootElement, architecture, current, key.IsConfigured);
        if (release == null && (json.RootElement.GetProperty("draft").GetBoolean() ||
                               json.RootElement.GetProperty("prerelease").GetBoolean()))
            throw new Unavailable("UpdateInvalidRelease");
        if (release != null && key.IsConfigured)
        {
            if (release.Signature == null) throw new Unavailable("UpdateSignatureRequired");
            string hash = release.Sha256 ?? UpdateMetadata.ReadChecksum(
                await ReadTextAsync(client, release.Checksums ?? throw new Unavailable("UpdateInvalidRelease"),
                    65_536, false, token) ?? throw new Unavailable("UpdateInvalidRelease"), release.AssetName);
            string sig = await ReadTextAsync(client, release.Signature, 4096, false, token)
                ?? throw new Unavailable("UpdateSignatureRequired");
            var spec = new UpdatePackageSpec(release.Tag, release.Architecture, release.AssetName,
                release.Size, hash, sig.Trim());
            spec.Validate(current, architecture);
            key.Verify(spec);
            release = release with { Sha256 = hash };
        }
        return release;
    }

    private static async Task<string?> ReadTextAsync(HttpClient client, Uri uri, int limit,
        bool optionalNotFound, CancellationToken token)
    {
        using var response = await DownloadSafety.OpenAsync(client, uri, token);
        if (optionalNotFound && response.StatusCode == HttpStatusCode.NotFound) return null;
        RequireSuccess(response);
        if (response.StatusCode != HttpStatusCode.OK) throw new Unavailable("UpdateInvalidRelease");
        return new UTF8Encoding(false, true).GetString(await ReadBoundedAsync(response, limit, token));
    }

    private static async Task<byte[]> ReadBoundedAsync(HttpResponseMessage response, int limit, CancellationToken token)
    {
        if (response.Content.Headers.ContentLength > limit) throw new Unavailable("UpdateInvalidRelease");
        await using var input = await response.Content.ReadAsStreamAsync(token);
        using var output = new MemoryStream();
        var buffer = new byte[4096];
        int n;
        while ((n = await input.ReadAsync(buffer.AsMemory(), token)) > 0)
        {
            if (output.Length + n > limit) throw new Unavailable("UpdateInvalidRelease");
            output.Write(buffer, 0, n);
        }
        return output.ToArray();
    }
}
