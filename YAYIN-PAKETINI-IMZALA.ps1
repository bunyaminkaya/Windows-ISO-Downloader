param(
    [Parameter(Mandatory=$true)][string]$ZipPath,
    [Parameter(Mandatory=$true)][ValidatePattern('^v\d+\.\d+\.\d+$')][string]$Tag,
    [string]$PfxPath,
    [Security.SecureString]$PfxPassword
)
$ErrorActionPreference = 'Stop'
$zip = Get-Item -LiteralPath $ZipPath
if ($zip.PSIsContainer -or $zip.Length -lt 1000000 -or $zip.Length -gt 300000000) { throw 'Invalid release ZIP size.' }
$v = [version]$Tag.Substring(1)
if ($Tag -cne ('v'+$v.ToString(3))) { throw 'Noncanonical release tag.' }
$arch = $null
foreach ($a in @('x64','arm64')) {
    $names = @("Windows-ISO-Downloader-win-$a-IMZALI.zip","Windows-ISO-Downloader-V$($v.ToString(3))-Windows-$a-IMZALI.zip",
        "Windows-ISO-Downloader-win-$a.zip","Windows-ISO-Downloader-V$($v.ToString(3))-Windows-$a.zip")
    if ($zip.Name -in $names) { $arch = $a }
}
if (-not $arch) { throw 'ZIP name does not match release architecture/version.' }
$trust = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'WindowsISODownloader\UpdateTrust.json') -Raw | ConvertFrom-Json
if (-not $trust.Modulus -or -not $trust.Exponent) { throw 'Bootstrap the publisher key, then build with its public key before signing.' }
# A password-protected PFX is loaded ephemerally. Never create or install a key here.
. (Join-Path $PSScriptRoot 'PFX-YARDIMCI.ps1')
if ([string]::IsNullOrWhiteSpace($PfxPath)) { $PfxPath = Get-WidPrimaryPfx }
if (-not (Test-Path -LiteralPath $PfxPath -PathType Leaf)) { throw 'Private PFX missing. Restore your verified backup; never create a different key.' }
$ownsPassword = $false
$cert = $null
$key = $null
try {
    if ($null -eq $PfxPassword) { $PfxPassword = Read-Host 'PFX password' -AsSecureString; $ownsPassword = $true }
    $cert = [Security.Cryptography.X509Certificates.X509Certificate2]::new($PfxPath,$PfxPassword,[Security.Cryptography.X509Certificates.X509KeyStorageFlags]::EphemeralKeySet)
    if (-not $cert.HasPrivateKey) { throw 'PFX does not contain a private key.' }
    $key = [Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($cert)
    if ($null -eq $key -or $key.KeySize -lt 3072) { throw 'At least RSA-3072 is required.' }
    $p = $key.ExportParameters($false)
    if ([Convert]::ToBase64String($p.Modulus) -cne $trust.Modulus -or [Convert]::ToBase64String($p.Exponent) -cne $trust.Exponent) {
        throw 'The signing key does not match the embedded publisher trust anchor.'
    }
    # Inspect the exact ZIP that is being signed. Never execute contents in the signing script.
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($zip.FullName)
    $tmp = Join-Path ([IO.Path]::GetTempPath()) ('wid-release-check-'+[guid]::NewGuid().ToString('N')+'.exe')
    try {
        $required = @('Windows ISO Downloader.exe')
        if ($v -lt [version]'3.6.16' -or $zip.Name -match '-IMZALI\.zip$') { $required += @('Fido.ps1','FIDO-LICENSE.txt','INTER-OFL.txt') }
        if ($v -ge [version]'3.6.16' -and @($archive.Entries | Where-Object { $_.Name }).Count -ne $required.Count) { throw 'Unexpected release package files.' }
        foreach ($name in $required) {
            $entries = @($archive.Entries | Where-Object Name -eq $name)
            if ($entries.Count -ne 1 -or $entries[0].Length -le 0) { throw "Missing/ambiguous release file: $name" }
            if ($name -eq 'Windows ISO Downloader.exe') {
                if ($entries[0].Length -gt 500000000) { throw 'Invalid EXE size.' }
                [IO.Compression.ZipFileExtensions]::ExtractToFile($entries[0],$tmp,$false)
            }
        }
        # All release builds from v3.6.18 use uncompressed single-file bundling.
        # Refuse even a same-version EXE if the exact public trust resource is missing.
        if ($v -ge [version]'3.6.18') {
            $trustPath = Join-Path $PSScriptRoot 'WindowsISODownloader\UpdateTrust.json'
            if (-not (Test-WidEmbeddedTrust $tmp $trustPath)) {
                throw 'EXE does not contain the exact current public trust anchor. Download the rebuilt draft; never sign the old draft.'
            }
        }
        $product = [Diagnostics.FileVersionInfo]::GetVersionInfo($tmp).ProductVersion.Split('+')[0]
        $actual = [version]$product
        if ($actual.ToString(3) -ne $v.ToString(3) -or $actual.Revision -gt 0) { throw 'EXE version does not match release tag.' }
        $stream = [IO.File]::OpenRead($tmp)
        try {
            $reader = [IO.BinaryReader]::new($stream)
            if ($reader.ReadUInt16() -ne 0x5a4d) { throw 'Not a PE executable.' }
            $stream.Position = 0x3c
            $pe = $reader.ReadInt32()
            if ($pe -lt 64 -or $pe -gt ($stream.Length-6)) { throw 'Invalid PE offset.' }
            $stream.Position = $pe
            if ($reader.ReadUInt32() -ne 0x4550) { throw 'Invalid PE header.' }
            $machine = $reader.ReadUInt16()
            if (($arch -eq 'x64' -and $machine -ne 0x8664) -or ($arch -eq 'arm64' -and $machine -ne 0xaa64)) { throw 'EXE architecture mismatch.' }
        } finally { $stream.Dispose() }
    } finally { $archive.Dispose(); if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Force } }
    $hash = (Get-FileHash -LiteralPath $zip.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    $size = $zip.Length.ToString([Globalization.CultureInfo]::InvariantCulture)
    $message = @('WID-UPDATE-V1','bunyaminkaya/Windows-ISO-Downloader',$Tag,$arch,$zip.Name,$size,$hash,'') -join "`n"
    $bytes = [Text.Encoding]::UTF8.GetBytes($message)
    $signature = $key.SignData($bytes,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
    if (-not $key.VerifyData($bytes,$signature,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)) { throw 'Signature self-check failed.' }
    $destination = $zip.FullName+'.sig'
    $out = [IO.FileStream]::new($destination,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
    try { $data = [Text.Encoding]::ASCII.GetBytes([Convert]::ToBase64String($signature)); $out.Write($data,0,$data.Length); $out.Flush($true) }
    finally { $out.Dispose() }
    Write-Host "Signature created: $destination" -ForegroundColor Green
    Write-Host "SHA256: $hash"
    Write-Host 'Upload the unchanged ZIP and its matching .sig asset to the exact GitHub release tag.'
 } finally {
    if ($key) { $key.Dispose() }
    if ($cert) { $cert.Dispose() }
    if ($ownsPassword -and $PfxPassword) { $PfxPassword.Dispose() }
}
