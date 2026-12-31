# Run local tests only. No publication, signature creation, program replacement or ISO download.
param([string]$IsoPath, [switch]$VerifyMicrosoftLinks, [switch]$VerifyUpdateLinks)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$log = Join-Path $root 'WID-3.6.18-TEST-SONUCU.log'
$dll = Join-Path $root 'Tests\CatalogTests.csproj'
$wpf = Join-Path $root 'Tests\ViewportWpfSmoke\ViewportWpfSmoke.csproj'
$project = Join-Path $root 'WindowsISODownloader\WindowsISODownloader.csproj'
$exe = Join-Path $root 'WindowsISODownloader\bin\Release\net8.0-windows\Windows ISO Downloader.exe'
$exit = 1
function Invoke-Checked([string]$Label,[scriptblock]$Command) {
    Write-Host ""
    Write-Host "=== $Label ===" -ForegroundColor Cyan
    $global:LASTEXITCODE = 0
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "$Label failed (exit $LASTEXITCODE)." }
    Write-Host "PASS: $Label" -ForegroundColor Green
}
Push-Location -LiteralPath $root
try {
    Start-Transcript -LiteralPath $log -Force | Out-Null
    $dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
    $dotnetPath = if ($dotnet) { $dotnet.Source } else { Join-Path $env:ProgramFiles 'dotnet\dotnet.exe' }
    if (!(Test-Path -LiteralPath $dotnetPath -PathType Leaf)) { throw '.NET 8 SDK dotnet.exe not found.' }
    if (-not (& $dotnetPath --list-sdks | Where-Object { $_ -match '^8\.' })) {
        throw '.NET 8 SDK is required. Install Microsoft .NET 8 SDK separately, then rerun this test.'
    }
    Write-Host 'Windows ISO Downloader v3.6.18 - Stage 1 technical tests.'
    Write-Host 'No update, installation, real ISO download or GitHub publication is performed.'
    $python = Get-Command python.exe -ErrorAction SilentlyContinue
    if ($python -and $python.Source -notlike "*\WindowsApps\*") {
        foreach ($test in (Get-ChildItem -LiteralPath (Join-Path $root 'Scripts') -Filter 'test_*.py' | Sort-Object Name)) {
            Invoke-Checked $test.Name { & $python.Source -X utf8 $test.FullName }
        }
    } else { Write-Host 'SKIP: Python static checks (Python is not installed). The supplied report records these checks separately.' -ForegroundColor Yellow }
    Invoke-Checked 'Installer source staging / manifest' { & (Join-Path $root 'Tests\InstallerSourceRegression.ps1') }
    Invoke-Checked 'WPF application build' { & $dotnetPath build $project -c Release }
    Invoke-Checked 'Catalog, transfer, history, package and compatibility regressions' { & $dotnetPath run --project $dll -c Release }
    if ($VerifyUpdateLinks) {
        Invoke-Checked 'Live GitHub update discovery and publisher signature (no installation)' { & $dotnetPath run --project $dll -c Release -- --live-update-check }
    } else { Write-Host 'SKIP: Live GitHub update links. Use -VerifyUpdateLinks to opt in.' -ForegroundColor Yellow }
    Invoke-Checked 'Native WPF layout / queue state regression' { & $dotnetPath run --project $wpf -c Release }
    Invoke-Checked 'Native hardware collection' { & $dotnetPath run --project $dll -c Release -- --native-hardware }
    if ($IsoPath) {
        $resolved = (Resolve-Path -LiteralPath $IsoPath).Path
        Invoke-Checked 'Read-only real ISO metadata' { & $dotnetPath run --project $dll -c Release -- --native-iso $resolved }
    } else { Write-Host 'SKIP: Real ISO mount test. Provide -IsoPath with an existing Windows installation ISO.' -ForegroundColor Yellow }
    if ($VerifyMicrosoftLinks) {
        # Use the app's real catalog and resolver, but never download the ISO.
        # Signed URLs are captured only in temporary files; no tokens go into the report.
        Invoke-Checked 'Microsoft live catalog / link resolution (no ISO download)' {
            $temp = Join-Path ([IO.Path]::GetTempPath()) ('wid-live-' + [guid]::NewGuid().ToString('N'))
            New-Item -ItemType Directory -Path $temp | Out-Null
            try {
                foreach ($target in @('win10 x64','win10 x86','win11 x64','win11 arm64')) {
                    $product,$arch = $target.Split(' ')
                    $out = Join-Path $temp 'stdout.json'
                    $err = Join-Path $temp 'stderr.txt'
                    $process = Start-Process -FilePath $exe -ArgumentList "--product $product --arch $arch --release Latest --lang Turkish --url-only --json" -PassThru -RedirectStandardOutput $out -RedirectStandardError $err
                    $null = $process.Handle
                    try {
                        if (!$process.WaitForExit(120000)) { $process.Kill(); throw "Microsoft lookup timeout: $target" }
                        $process.WaitForExit()
                        if ($process.ExitCode -ne 0) { throw "Microsoft lookup unsuccessful: $target (network, regional limits or product availability may be responsible)." }
                        try {
                            $result = Get-Content -LiteralPath $out -Raw -Encoding UTF8 | ConvertFrom-Json
                            $uri = [uri]$result.url
                        } catch { throw "Microsoft lookup returned unreadable metadata: $target" }
                        if ($uri.Scheme -ne 'https' -or !$uri.IsDefaultPort -or $result.extension -ne '.iso') { throw "Unexpected link format: $target" }
                        Write-Host ("PASS: " + $target + " - " + $uri.Host + " / ISO")
                    } finally { $process.Dispose() }
                }
            } finally { Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue }
        }
    } else { Write-Host 'SKIP: Microsoft live link resolution. Use -VerifyMicrosoftLinks to opt in.' -ForegroundColor Yellow }
    Write-Host ''
    Write-Host 'All executed technical tests passed. Skipped tests and real network / ARM64 test remain separate.' -ForegroundColor Green
    $exit = 0
} catch {
    Write-Host ('FAIL: ' + $_.Exception.Message) -ForegroundColor Red
} finally {
    try { Stop-Transcript | Out-Null } catch {}
    Pop-Location
}
Write-Host ("Report: " + $log)
if ($exit -eq 0) { Write-Host ("Test executable (not installed): " + $exe) }
exit $exit
