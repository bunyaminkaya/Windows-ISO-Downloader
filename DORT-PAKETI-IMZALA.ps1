# Release helper. Only use the final GitHub draft packages for this source version.
$ErrorActionPreference = 'Stop'
[xml]$project = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'WindowsISODownloader\WindowsISODownloader.csproj') -Raw
$tag = 'v' + [string]$project.Project.PropertyGroup.Version
if ($tag -notmatch '^v\d+\.\d+\.\d+$') { throw 'Invalid project version.' }
$dir = Join-Path $PSScriptRoot 'IMZALANACAK-PAKETLER'
$trust = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'WindowsISODownloader\UpdateTrust.json') -Raw | ConvertFrom-Json
if (-not $trust.Modulus -or -not $trust.Exponent) {
    throw 'The current publisher trust anchor is required. Do not generate a different key.'
}
$names = @('Windows-ISO-Downloader-win-x64.zip','Windows-ISO-Downloader-win-arm64.zip','Windows-ISO-Downloader-win-x64-IMZALI.zip','Windows-ISO-Downloader-win-arm64-IMZALI.zip')
$sums = Join-Path $dir 'SHA256SUMS.txt'
if (-not (Test-Path -LiteralPath $sums -PathType Leaf)) {
    throw 'Download SHA256SUMS.txt from the final GitHub release draft into IMZALANACAK-PAKETLER.'
}
$lines = @(Get-Content -LiteralPath $sums)
$paths = @()
# The superseded 3.6.18 draft contained the lost v1 public key.
$obsolete = @(
    '29933d82d645a1372d58c0121e313890622a48f8c220e2637c4833217a331e1b',
    '590b27ab36d7086a534b849f25b65d3ff49492a944a9b840c96094d111fb4044',
    '72971f8bba4beabce9940dea586d4a893e5f9f5b76086bad8358414614740f41',
    '7e0c716d1b2f24fdb364f7bbc5d5f9e4049451955beb14caea6a24d6576ac446'
)
foreach ($name in $names) {
    $zip = Join-Path $dir $name
    if (-not (Test-Path -LiteralPath $zip -PathType Leaf)) { throw "Missing final draft ZIP: $name" }
    if (Test-Path -LiteralPath ($zip+'.sig')) { throw "Signature already exists: $name.sig. Keep existing signatures separately before re-signing." }
    $pattern = '^([a-fA-F0-9]{64})\s+' + [regex]::Escape($name) + '\s*$'
    $matching = @($lines | Where-Object { $_ -match $pattern })
    if ($matching.Count -ne 1) { throw "Missing or ambiguous SHA256SUMS entry: $name" }
    $expected = [regex]::Match($matching[0],$pattern).Groups[1].Value.ToLowerInvariant()
    $actual = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($tag -ceq 'v3.6.18' -and $actual -in $obsolete) { throw 'This ZIP belongs to the obsolete v1-key draft. Download the NEW v2-key draft.' }
    if ($expected -cne $actual) { throw "SHA-256 mismatch: $name" }
    $paths += $zip
    Write-Host "$name : SHA-256 OK" -ForegroundColor Green
}
Write-Host ''
Write-Host "Release: $tag"
Write-Host 'Sign ONLY the final GitHub draft built AFTER the public key was added.'
Write-Host 'Do not sign older test artifacts or files from other sources.'
if ((Read-Host 'Final GitHub draft files verified? Type EVET to sign all four') -cne 'EVET') {
    throw 'Signing canceled.'
}
# Only request the locally held password after all four hash checks and confirmation.
. (Join-Path $PSScriptRoot 'PFX-YARDIMCI.ps1')
$pfx = Get-WidPrimaryPfx
if (-not (Test-Path -LiteralPath $pfx -PathType Leaf)) {
    $pfx = (Read-Host 'Existing private PFX full path (restore from verified backup if necessary)').Trim().Trim('"')
    if (-not (Test-Path -LiteralPath $pfx -PathType Leaf)) { throw 'Private PFX not found; no signature was created.' }
    $pfx = (Get-Item -LiteralPath $pfx).FullName
}
$password = Read-Host 'Publisher PFX password' -AsSecureString
$created = @()
try {
    $pub = Get-WidPfxPublic $pfx $password
    Assert-WidSamePublic $pub $trust
    Write-Host 'PASS: private PFX matches the embedded publisher public key.' -ForegroundColor Green
    foreach ($zip in $paths) {
        & (Join-Path $PSScriptRoot 'YAYIN-PAKETINI-IMZALA.ps1') -ZipPath $zip -Tag $tag -PfxPath $pfx -PfxPassword $password
        $created += ($zip+'.sig')
    }
    foreach ($sig in $created) {
        $raw = [Convert]::FromBase64String([IO.File]::ReadAllText($sig).Trim())
        if ($raw.Length -ne [Convert]::FromBase64String($trust.Modulus).Length) {
            throw "Invalid signature length: $sig"
        }
    }
} catch {
    # Do not leave a partially signed pair. Remove only files this run created.
    foreach ($sig in $created) {
        if (Test-Path -LiteralPath $sig -PathType Leaf) {
            Remove-Item -LiteralPath $sig -Force
        }
    }
    throw
} finally { if ($password) { $password.Dispose() } }
Write-Host 'All four release signatures are ready.' -ForegroundColor Green
