using System.IO;
using System.Text.Json;

namespace WindowsISODownloader;

internal sealed record DownloadHistoryEntry(DateTimeOffset Completed, string Product, string Release, string Architecture, string Language, string Path, long Bytes, string Sha256);
internal sealed class DownloadHistory
{
    private static readonly object Gate = new();
    private readonly string _path;
    internal DownloadHistory(string? path = null) => _path = path ?? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WID", "download-history.json");
    internal IReadOnlyList<DownloadHistoryEntry> Read()
    {
        lock (Gate)
        {
            if (!File.Exists(_path)) return Array.Empty<DownloadHistoryEntry>();
            return JsonSerializer.Deserialize<List<DownloadHistoryEntry>>(File.ReadAllText(_path)) ?? throw new IOException("Invalid download history.");
        }
    }
    internal void Add(DownloadHistoryEntry entry)
    {
        lock (Gate)
        {
            var folder = System.IO.Path.GetDirectoryName(_path)!;
            Directory.CreateDirectory(folder);
            using var lease = new FileStream(_path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
            var entries = Read().Prepend(entry).Take(500).ToArray();
            var temp = System.IO.Path.Combine(folder, Guid.NewGuid().ToString("N") + ".history.tmp");
            try
            {
                File.WriteAllText(temp, JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(temp, _path, true);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
    internal void Clear()
    {
        lock (Gate)
        {
            if (!Directory.Exists(System.IO.Path.GetDirectoryName(_path))) return;
            using var lease = new FileStream(_path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
            File.Delete(_path);
        }
    }
}
