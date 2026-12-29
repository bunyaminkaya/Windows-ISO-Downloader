using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;

namespace WindowsISODownloader;

// Only fixed scripts are supplied by the application. User paths travel as
// environment values, never as executable PowerShell syntax.
internal static class WindowsToolProcess
{
    internal static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    internal static async Task<T> JsonAsync<T>(string script, IReadOnlyDictionary<string, string>? values = null, int timeoutSeconds = 60)
    {
        string exe = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
        string prefix = "$ErrorActionPreference='Stop'; $ProgressPreference='SilentlyContinue'; $WarningPreference='SilentlyContinue'; $VerbosePreference='SilentlyContinue'; $InformationPreference='SilentlyContinue'; [Console]::OutputEncoding=[Text.UTF8Encoding]::new($false); ";
        var start = new ProcessStartInfo(exe)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var arg in new[] { "-NoProfile", "-NonInteractive", "-EncodedCommand", Convert.ToBase64String(Encoding.Unicode.GetBytes(prefix + script)) })
            start.ArgumentList.Add(arg);
        if (values != null) foreach (var pair in values) start.Environment[pair.Key] = pair.Value;
        using var process = Process.Start(start) ?? throw new IOException("Could not start Windows PowerShell.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
        try { await process.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException)
        {
            try { if (!process.HasExited) process.Kill(true); } catch { }
            throw new TimeoutException("Windows tool timed out. If an ISO was attached, check it in File Explorer.");
        }
        string stdout = await output, stderr = await error;
        if (process.ExitCode != 0) throw new IOException("Windows tool failed: " + (stderr.Length > 600 ? stderr[..600] : stderr).Trim());
        if (stdout.Length > 2_000_000) throw new IOException("Windows tool returned an oversized result.");
        var result = JsonSerializer.Deserialize<T>(stdout.Trim().TrimStart('\uFEFF'), JsonOptions);
        if (result is null) throw new IOException("Windows tool did not return a result.");
        return result;
    }
}

internal sealed class MountedIso : IAsyncDisposable
{
    private readonly string _path;
    private readonly bool _owned;
    internal string Root { get; }
    private MountedIso(string path, string root, bool owned) { _path = path; Root = root; _owned = owned; }
    private sealed record MountResult(string Root, bool Owned);
    internal static async Task<MountedIso> OpenAsync(string path)
    {
        path = Path.GetFullPath(path);
        if (!File.Exists(path) || !Path.GetExtension(path).Equals(".iso", StringComparison.OrdinalIgnoreCase)) throw new IOException("Select an existing ISO file.");
        const string script = """
            $p=$env:WID_TOOL_ISO
            $owned=$false
            try {
              $image=Get-DiskImage -ImagePath $p
              if(-not $image.Attached) {
                $image=Mount-DiskImage -ImagePath $p -StorageType ISO -Access ReadOnly -PassThru
                $owned=$true
              }
              $letter=$null
              for($i=0;$i -lt 20 -and -not $letter;$i++) {
                $letter=($image | Get-Volume | Where-Object DriveLetter | Select-Object -First 1).DriveLetter
                if(-not $letter){Start-Sleep -Milliseconds 250}
              }
              if(-not $letter){throw 'The ISO has no accessible drive letter.'}
              @{Root=([string]$letter+':\');Owned=$owned} | ConvertTo-Json -Compress
            } catch {
              if($owned){try{Dismount-DiskImage -ImagePath $p -ErrorAction Stop | Out-Null}catch{}}
              throw
            }
            """;
        var result = await WindowsToolProcess.JsonAsync<MountResult>(script, new Dictionary<string, string> { ["WID_TOOL_ISO"] = path }, 90);
        var mount = new MountedIso(path, result.Root, result.Owned);
        if (!System.Text.RegularExpressions.Regex.IsMatch(result.Root ?? "", @"^[A-Za-z]:\\$") || !Directory.Exists(result.Root))
        {
            await mount.DisposeAsync();
            throw new IOException("The mounted ISO has no accessible volume.");
        }
        return mount;
    }
    public async ValueTask DisposeAsync()
    {
        if (!_owned) return;
        // Never detach an image that was already mounted before this operation.
        const string script = """
            if((Get-DiskImage -ImagePath $env:WID_TOOL_ISO).Attached) {
              Dismount-DiskImage -ImagePath $env:WID_TOOL_ISO | Out-Null
            }
            @{Ok=$true} | ConvertTo-Json -Compress
            """;
        await WindowsToolProcess.JsonAsync<JsonElement>(script, new Dictionary<string, string> { ["WID_TOOL_ISO"] = _path }, 60);
    }
}
