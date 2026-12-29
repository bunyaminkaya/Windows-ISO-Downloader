using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using WindowsISODownloader;

internal static class Stage1Tests
{
    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    internal static async Task RunAsync()
    {
        var folder = Path.Combine(Path.GetTempPath(), "wid-stage1-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var original = new Uri("https://software.download.microsoft.com/Win11_25H2_x64.iso?token=expired");
            var replacement = new Uri("https://software.download.microsoft.com/Win11_25H2_x64.iso?token=new");
            var bytes = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };
            var hash = Convert.ToHexString(SHA256.HashData(bytes));
            string partial = Path.Combine(folder, "image.iso.part");
            File.WriteAllBytes(partial, bytes[..3]);
            File.WriteAllText(partial + ".json", JsonSerializer.Serialize(new ResumeMetadata("key", "\"valid\"", 8)));
            int refreshCount = 0;
            using (var client = new HttpClient(new Handler(request =>
            {
                Check(request.Headers.Range?.Ranges.Single().From == 3, "Resume range discarded on refresh");
                Check(request.Headers.IfRange?.EntityTag?.Tag == "\"valid\"", "Strong validator missing");
                if (request.RequestUri == original) return new HttpResponseMessage(HttpStatusCode.Forbidden);
                Check(request.RequestUri == replacement, "Unexpected renewed URL");
                var response = Reply(bytes[3..], HttpStatusCode.PartialContent);
                response.Content.Headers.ContentRange = new ContentRangeHeaderValue(3, 7, 8);
                return response;
            })))
            {
                var actual = await ResumableDownload.RunAsync(client, original, partial, "key", ".iso", 1, hash, _ => {}, default, TimeSpan.Zero,
                    _ => { refreshCount++; return Task.FromResult(replacement); });
                Check(refreshCount == 1 && actual == hash && File.ReadAllBytes(partial).SequenceEqual(bytes), "Renewal / resume failure");
            }
            File.WriteAllBytes(partial, bytes[..3]);
            File.WriteAllText(partial + ".json", JsonSerializer.Serialize(new ResumeMetadata("key", "\"valid\"", 8)));
            using (var client = new HttpClient(new Handler(_ => new(HttpStatusCode.Forbidden))))
            {
                bool rejected = false;
                try { await ResumableDownload.RunAsync(client, original, partial, "key", ".iso", 1, null, _ => {}, default, TimeSpan.Zero,
                    _ => Task.FromResult(new Uri("https://software.download.microsoft.com/Win11_26H2_x64.iso"))); }
                catch (InvalidOperationException) { rejected = true; }
                Check(rejected && File.ReadAllBytes(partial).SequenceEqual(bytes[..3]), "Changed media path accepted or partial destroyed");
            }
            int refreshAttempts = 0;
            using (var client = new HttpClient(new Handler(_ => new(HttpStatusCode.Forbidden))))
            {
                bool failed = false;
                try { await ResumableDownload.RunAsync(client, original, partial, "key", ".iso", 1, null, _ => {}, default, TimeSpan.Zero, _ =>
                    { refreshAttempts++; return Task.FromResult(replacement); }); }
                catch (HttpRequestException) { failed = true; }
                Check(failed && refreshAttempts == 1, "Refresh must be bounded");
            }
            File.Delete(partial); File.Delete(partial + ".json");
            using (var client = new HttpClient(new Handler(_ => Reply(bytes, HttpStatusCode.OK))))
            {
                var watch = Stopwatch.StartNew();
                var actual = await ResumableDownload.RunAsync(client, original, partial, "key", ".iso", 1, hash, _ => {}, default, bytesPerSecond: 8);
                Check(actual == hash && watch.Elapsed >= TimeSpan.FromMilliseconds(850), "Rate limit not applied");
            }
            var historyPath = Path.Combine(folder, "history.json");
            var store = new DownloadHistory(historyPath);
            var entry = new DownloadHistoryEntry(DateTimeOffset.UtcNow, "Windows 11", "25H2", "x64", "Turkish", partial, 8, hash);
            Check(store.Read().Count == 0, "Empty history not empty");
            store.Add(entry); store.Add(entry with { Release = "24H2" });
            var saved = new DownloadHistory(historyPath).Read();
            Check(saved.Count == 2 && saved[0].Release == "24H2" && saved[1].Sha256 == hash, "History persistence/order failure");
            store.Clear(); Check(!File.Exists(historyPath) && File.Exists(partial), "History clear deleted a download or retained records");
            File.WriteAllText(historyPath, "not json"); bool corrupt = false;
            try { store.Add(entry); } catch (JsonException) { corrupt = true; }
            Check(corrupt && File.ReadAllText(historyPath) == "not json", "Corrupt history was silently replaced");
            Console.WriteLine("PASS: bounded same-file link refresh, preserved partial, throttling, persisted and safe history.");
        }
        finally { Directory.Delete(folder, true); }
    }
    private static HttpResponseMessage Reply(byte[] body, HttpStatusCode code)
    {
        var response = new HttpResponseMessage(code) { Content = new ByteArrayContent(body) };
        response.Headers.ETag = new EntityTagHeaderValue("\"valid\"");
        return response;
    }
    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> callback) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        { var response = callback(request); response.RequestMessage = request; return Task.FromResult(response); }
    }
}
