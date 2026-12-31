# Diagnostic only: sequential Turkish x64 ISO link + byte-zero checks.
# No installation, update, ISO data file or publishing.
param([string]$Drive = 'D:')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$project = Join-Path $root 'WindowsISODownloader\WindowsISODownloader.csproj'
$exe = Join-Path $root 'WindowsISODownloader\bin\Release\net8.0-windows\Windows ISO Downloader.exe'
$log = Join-Path $root 'WID-3.6.18-ISO-TANI.log'
$temp = Join-Path ([IO.Path]::GetTempPath()) ('wid-probe-' + [guid]::NewGuid().ToString('N'))
$processes = @()
$failed = 0
Push-Location -LiteralPath $root
try {
    Start-Transcript -LiteralPath $log -Force | Out-Null
    Write-Host 'Windows ISO Downloader 3.6.18 - sequential ISO diagnostic'
    $dotnet = Get-Command dotnet.exe -ErrorAction Stop
    & $dotnet.Source build $project -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Application build failed.' }
    if ($Drive -notmatch '^[A-Za-z]:$') { throw 'Drive must be a letter, e.g. D:' }
    $disk = $null
    try {
        $disk = [System.IO.DriveInfo]::new($Drive)
        if ($disk.IsReady) {
            Write-Host ("Target {0} | filesystem: {1} | free: {2:N2} GiB" -f $disk.Name,$disk.DriveFormat,($disk.AvailableFreeSpace / 1GB))
            if ($disk.DriveFormat -eq 'FAT32') { Write-Host 'WARNING: FAT32 cannot store an ISO larger than 4 GiB.' -ForegroundColor Yellow }
        } else { Write-Host 'Target drive not ready.' -ForegroundColor Yellow; $disk = $null }
    } catch { Write-Host 'Target drive metadata unavailable.' -ForegroundColor Yellow; $disk = $null }
    New-Item -ItemType Directory -Path $temp | Out-Null
    $required = 0L
    foreach ($product in @('win10','win11')) {
        $out = Join-Path $temp "$product.json"
        $err = Join-Path $temp "$product.err"
        $p = Start-Process -FilePath $exe -ArgumentList "--product $product --release Latest --arch x64 --lang Turkish --ui-lang en --probe --json" -PassThru -RedirectStandardOutput $out -RedirectStandardError $err
        $null = $p.Handle
        $job = [pscustomobject]@{ Product = $product; Proc = $p; Output = $out }
        $processes += $job
        # Do not launch a second resolver until the first result is known.
        if (-not $p.WaitForExit(210000)) {
            $p.Kill()
            Write-Host ("FAIL: {0}: probe timeout" -f $job.Product) -ForegroundColor Red
            $failed++; continue
        }
        $p.WaitForExit()
        try { $result = Get-Content -LiteralPath $job.Output -Raw -Encoding UTF8 | ConvertFrom-Json }
        catch { Write-Host ("FAIL: {0}: unreadable probe result" -f $job.Product) -ForegroundColor Red; $failed++; continue }
        if ($p.ExitCode -ne 0 -or -not $result.success) {
            # The --probe error formatter omits signed URLs and raw Fido output.
            Write-Host ("FAIL: {0} | {1} | {2}" -f $job.Product,$result.stage,$result.error) -ForegroundColor Red
            $failed++
            if ($result.restricted) {
                Write-Host 'STOP: Microsoft explicitly rejected the link request. Remaining probes skipped; no automatic retry.' -ForegroundColor Yellow
                break
            }
            continue
        }
        Write-Host ("PASS: {0} | HTTP {1} | range={2} | {3} | {4}" -f $job.Product,$result.http,$result.range,$result.host,$result.filename) -ForegroundColor Green
        if ($null -ne $result.bytes) {
            $required += [long]$result.bytes
            Write-Host ("ISO size: {0:N2} GiB" -f ([long]$result.bytes / 1GB))
        } else { Write-Host 'ISO size unknown; free space cannot be confirmed.' -ForegroundColor Yellow }
        if (-not $result.range) { Write-Host 'WARNING: server did not honor byte range; safe resume may restart.' -ForegroundColor Yellow }
    }
    if ($disk -and $required -gt 0) {
        Write-Host ("Total size for successful probes: {0:N2} GiB; target free: {1:N2} GiB" -f ($required / 1GB),($disk.AvailableFreeSpace / 1GB))
        if ($disk.AvailableFreeSpace -lt ($required + 200000000)) {
            Write-Host 'WARNING: insufficient space for both complete ISO files.' -ForegroundColor Yellow
            $failed++
        }
    }
    if ($failed -eq 0) { Write-Host 'PASS: both probes completed. Full ISO transfer still requires GUI testing.' -ForegroundColor Green }
} catch {
    # Do not print raw process output, which could contain request credentials.
    Write-Host ('FAIL: diagnostic execution: ' + $_.Exception.GetType().Name + ' | 0x' + $_.Exception.HResult.ToString('X8')) -ForegroundColor Red
    $failed++
} finally {
    foreach ($job in $processes) {
        try { if (-not $job.Proc.HasExited) { $job.Proc.Kill() }; $job.Proc.Dispose() } catch {}
    }
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue }
    try { Stop-Transcript | Out-Null } catch {}
    Pop-Location
}
Write-Host ("Report: " + $log)
if ($failed -ne 0) { exit 1 }
exit 0
