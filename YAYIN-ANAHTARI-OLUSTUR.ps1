# Historical filename - verifies the existing v2 key, NEVER generates a replacement.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'PFX-YARDIMCI.ps1')
$trustPath = Join-Path $PSScriptRoot 'WindowsISODownloader\UpdateTrust.json'
$trust = Get-Content -LiteralPath $trustPath -Raw | ConvertFrom-Json
$pfx = Get-WidPrimaryPfx
if (-not (Test-Path -LiteralPath $pfx -PathType Leaf)) {
    $pfx = (Read-Host 'Existing encrypted publisher PFX full path').Trim().Trim('"')
    if (-not (Test-Path -LiteralPath $pfx -PathType Leaf)) { throw 'Restore the verified PFX backup. Do not generate a different key.' }
}
$password = Read-Host 'PFX password' -AsSecureString
try {
    $public = Get-WidPfxPublic $pfx $password
    Assert-WidSamePublic $public $trust
    Write-Host 'PASS: password, RSA-3072 private key and current public trust anchor verified.' -ForegroundColor Green
    Write-Host 'Keep the PFX and password private. Do not replace UpdateTrust.json.'
} finally { if ($password) { $password.Dispose() } }
