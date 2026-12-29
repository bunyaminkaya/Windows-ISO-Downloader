# One-time publisher bootstrap. The private key is generated on YOUR PC, not in the ZIP.
$ErrorActionPreference = 'Stop'
$trustPath = Join-Path $PSScriptRoot 'WindowsISODownloader\UpdateTrust.json'
$trust = Get-Content -LiteralPath $trustPath -Raw | ConvertFrom-Json
$csp = [Security.Cryptography.CspParameters]::new(24)
$csp.KeyContainerName = 'BunyaminKaya.WindowsISODownloader.Update.v1'
$csp.KeyNumber = 2
$csp.Flags = [Security.Cryptography.CspProviderFlags]::UseExistingKey
$key = $null
try { $key = [Security.Cryptography.RSACryptoServiceProvider]::new(3072,$csp) }
catch {
    if ($trust.Modulus -or $trust.Exponent) { throw 'The existing publisher key is unavailable. Do not replace the published trust key.' }
    $csp.Flags = [Security.Cryptography.CspProviderFlags]::UseNonExportableKey
    $key = [Security.Cryptography.RSACryptoServiceProvider]::new(3072,$csp)
}
try {
    $key.PersistKeyInCsp = $true
    if ($key.KeySize -lt 3072) { throw 'Publisher key must be at least RSA-3072.' }
    $p = $key.ExportParameters($false)
    $public = [ordered]@{ Modulus = [Convert]::ToBase64String($p.Modulus); Exponent = [Convert]::ToBase64String($p.Exponent) }
    if (($trust.Modulus -or $trust.Exponent) -and ($trust.Modulus -cne $public.Modulus -or $trust.Exponent -cne $public.Exponent)) {
        throw 'Public key differs from the existing trust anchor. Refusing silent rotation.'
    }
    $json = $public | ConvertTo-Json -Compress
    [IO.File]::WriteAllText($trustPath,$json,[Text.UTF8Encoding]::new($false))
    Write-Host 'Publisher public key saved. Rebuild the application before distributing it.' -ForegroundColor Green
    Write-Host 'Private key stays in your Windows user cryptographic key store; never upload it.'
    Write-Host 'Keep UpdateTrust.json unchanged across future releases. Keep secure recovery/access to this Windows profile.'
} finally { if ($key) { $key.Dispose() } }
