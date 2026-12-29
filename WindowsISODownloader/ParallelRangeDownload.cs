using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;

namespace WindowsISODownloader;

internal static class ParallelRangeDownload
{
    internal static (long Start, long End)[] Plan(long length, int count)
    {
        if (count < 1 || length < count) throw new ArgumentOutOfRangeException(nameof(length));
        long block = length / count, remainder = length % count, start = 0;
        var ranges = new (long Start, long End)[count];
        for (int i = 0; i < count; i++)
        {
            long size = block + (i < remainder ? 1 : 0);
            ranges[i] = (start, start + size - 1);
            start += size;
        }
        return ranges;
    }
    private static string? Validator(HttpResponseMessage r) =>
        r.Headers.ETag is { IsWeak: false } e && e.Tag != "*" ? e.ToString() : null;

    private static bool ExactRange(HttpResponseMessage r, Uri origin, long start, long end, long total, string validator) =>
        r.StatusCode == HttpStatusCode.PartialContent &&
        Validator(r) == validator &&
        r.Content.Headers.ContentRange is { Unit: "bytes" } range &&
        range.From == start && range.To == end && range.Length == total &&
        r.Content.Headers.ContentLength == end - start + 1 &&
        r.Content.Headers.ContentEncoding.All(e => e.Equals("identity", StringComparison.OrdinalIgnoreCase)) &&
        DownloadSafety.HasExpectedFormat(origin, r.RequestMessage?.RequestUri ?? origin,
            r.Content.Headers.ContentDisposition?.FileNameStar ?? r.Content.Headers.ContentDisposition?.FileName, ".iso");

    internal static async Task<string?> TryRunAsync(HttpClient client, Uri uri, string partial, long minimum,
        string? expectedHash, Action<TransferProgress> progress, CancellationToken token, long parallelThreshold = 64 * 1024 * 1024)
    {
        string temp = partial + ".parallel." + Guid.NewGuid().ToString("N");
        try
        {
            long total;
            string validator, resource;
            using (var probe = await DownloadSafety.OpenAsync(client, uri, token, 0, null, 0))
            {
                if (probe.Content.Headers.ContentRange?.Length is not long length ||
                    length < Math.Max(Math.Max(minimum, parallelThreshold), 3) ||
                    Validator(probe) is not string tag || !ExactRange(probe, uri, 0, 0, length, tag)) return null;
                total = length; validator = tag;
                resource = (probe.RequestMessage?.RequestUri ?? uri).GetLeftPart(UriPartial.Path);
            }
            DownloadSafety.CheckSpace(partial, total);
            using var workers = CancellationTokenSource.CreateLinkedTokenSource(token);
            long received = 0, last = 0;
            var watch = Stopwatch.StartNew();
            await using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1,
                FileOptions.Asynchronous | FileOptions.RandomAccess))
            {
                file.SetLength(total);
                var handle = file.SafeFileHandle;
                async Task Transfer((long Start, long End) segment)
                {
                    try
                    {
                        using var response = await DownloadSafety.OpenAsync(client, uri, workers.Token, segment.Start, validator, segment.End);
                        if (!ExactRange(response, uri, segment.Start, segment.End, total, validator) ||
                            !string.Equals((response.RequestMessage?.RequestUri ?? uri).GetLeftPart(UriPartial.Path), resource, StringComparison.Ordinal))
                            throw new IOException("Server did not return the exact validated range.");
                        await using var input = await response.Content.ReadAsStreamAsync(workers.Token);
                        var buffer = new byte[1024 * 1024]; long pos = segment.Start;
                        while (true)
                        {
                            int read = await DownloadSafety.ReadChunkAsync(input, buffer, TimeSpan.FromSeconds(120), workers.Token);
                            if (read == 0) break;
                            if (read > segment.End - pos + 1) throw new IOException("Range exceeded.");
                            await RandomAccess.WriteAsync(handle, buffer.AsMemory(0, read), pos, workers.Token);
                            pos += read;
                            long done = Interlocked.Add(ref received, read), ms = watch.ElapsedMilliseconds;
                            long previous = Interlocked.Read(ref last);
                            if (ms - previous >= 250 && Interlocked.CompareExchange(ref last, ms, previous) == previous)
                                progress(new(done, total, done / Math.Max(0.001, watch.Elapsed.TotalSeconds), 0));
                        }
                        if (pos != segment.End + 1) throw new IOException("Incomplete range.");
                    }
                    catch { workers.Cancel(); throw; }
                }
                await Task.WhenAll(Plan(total, 3).Select(Transfer));
                if (received != total) throw new IOException("Incomplete download.");
                file.Flush(flushToDisk: true);
            }
            progress(new(total, total, total / Math.Max(0.001, watch.Elapsed.TotalSeconds), 0));
            string hash;
            await using (var file = File.OpenRead(temp))
                hash = Convert.ToHexString(await SHA256.HashDataAsync(file, token));
            if (expectedHash != null && !hash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("SHA-256 mismatch.");
            token.ThrowIfCancellationRequested();
            File.Move(temp, partial, false);
            return hash;
        }
        catch (Exception) when (token.IsCancellationRequested) { token.ThrowIfCancellationRequested(); throw; }
        catch (InvalidDataException) { throw; }
        catch (Exception ex) when (!token.IsCancellationRequested && ex is IOException or HttpRequestException or OperationCanceledException)
        {
            // Do not use possibly changed or incomplete segments; restart via the existing resumable engine.
            progress(new(0, null, 0, 1));
            return null;
        }
        finally
        {
            try { File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
