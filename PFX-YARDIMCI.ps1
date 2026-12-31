# WID offline PFX helper. No network operations, no key export to plaintext.
$ErrorActionPreference = 'Stop'

function Get-WidPrimaryPfx {
    Join-Path $env:LOCALAPPDATA 'BunyaminKaya\WID-YayinAnahtari\WID-Update-v2.pfx'
}

function Test-WidPasswordsEqual([Security.SecureString]$Left,[Security.SecureString]$Right) {
    if ($Left.Length -ne $Right.Length) { return $false }
    $a = [IntPtr]::Zero
    $b = [IntPtr]::Zero
    try {
        $a = [Runtime.InteropServices.Marshal]::SecureStringToGlobalAllocUnicode($Left)
        $b = [Runtime.InteropServices.Marshal]::SecureStringToGlobalAllocUnicode($Right)
        $diff = 0
        for ($i=0; $i -lt $Left.Length; $i++) {
            $diff = $diff -bor ([Runtime.InteropServices.Marshal]::ReadInt16($a,2*$i) -bxor [Runtime.InteropServices.Marshal]::ReadInt16($b,2*$i))
        }
        return ($diff -eq 0)
    } finally {
        if ($a -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeGlobalAllocUnicode($a) }
        if ($b -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeGlobalAllocUnicode($b) }
    }
}

function Get-WidPfxPublic([string]$Path,[Security.SecureString]$Password) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw 'PFX file was not found.' }
    $cert = $null
    $rsa = $null
    $verifier = $null
    $rng = $null
    try {
        # No certificate import, persisted key or plaintext export.
        $cert = [Security.Cryptography.X509Certificates.X509Certificate2]::new(
            $Path, $Password, [Security.Cryptography.X509Certificates.X509KeyStorageFlags]::EphemeralKeySet)
        if (-not $cert.HasPrivateKey) { throw 'The PFX contains no private key.' }
        $rsa = [Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($cert)
        if ($null -eq $rsa -or $rsa.KeySize -lt 3072) { throw 'At least RSA-3072 is required.' }
        $p = $rsa.ExportParameters($false)
        $verifier = [Security.Cryptography.RSA]::Create()
        $verifier.ImportParameters($p)
        $challenge = New-Object byte[] 32
        $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
        $rng.GetBytes($challenge)
        $sig = $rsa.SignData($challenge, [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
        if (-not $verifier.VerifyData($challenge,$sig,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)) {
            throw 'Private/public key challenge verification failed.'
        }
        return [pscustomobject][ordered]@{
            Modulus = [Convert]::ToBase64String($p.Modulus)
            Exponent = [Convert]::ToBase64String($p.Exponent)
        }
    } finally {
        if ($rng) { $rng.Dispose() }
        if ($verifier) { $verifier.Dispose() }
        if ($rsa) { $rsa.Dispose() }
        if ($cert) { $cert.Dispose() }
    }
}

function Assert-WidSamePublic($Left,$Right) {
    if ($Left.Modulus -cne $Right.Modulus -or $Left.Exponent -cne $Right.Exponent) { throw 'Public keys differ.' }
}

function Write-WidPublic([string]$Path,$Public) {
    if (Test-Path -LiteralPath $Path) {
        $existing = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
        Assert-WidSamePublic $existing $Public
        Write-Host 'Existing public key matches; not overwritten.' -ForegroundColor Green
        return
    }
    $json = $Public | ConvertTo-Json -Compress
    $bytes = [Text.UTF8Encoding]::new($false).GetBytes($json)
    $out = [IO.FileStream]::new($Path,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
    try { $out.Write($bytes,0,$bytes.Length); $out.Flush($true) } finally { $out.Dispose() }
}

# Bounded streaming ASCII search for the exact byte-for-byte embedded public JSON.
# The CI single-file bundle is explicitly uncompressed; ASCII public JSON is required.
function Test-WidEmbeddedTrust([string]$ExePath,[string]$TrustPath) {
    $expectedBytes = [IO.File]::ReadAllBytes($TrustPath)
    if ($expectedBytes.Length -lt 100 -or $expectedBytes.Length -gt 8192) { throw 'Invalid public trust file size.' }
    foreach ($b in $expectedBytes) { if ($b -gt 127) { throw 'Public trust file must be ASCII JSON without BOM.' } }
    $expected = [Text.Encoding]::ASCII.GetString($expectedBytes)
    $stream = [IO.File]::OpenRead($ExePath)
    try {
        $buffer = New-Object byte[] 1048576
        $tail = ''
        while (($n = $stream.Read($buffer,0,$buffer.Length)) -gt 0) {
            $chunk = $tail + [Text.Encoding]::ASCII.GetString($buffer,0,$n)
            if ($chunk.IndexOf($expected,[StringComparison]::Ordinal) -ge 0) { return $true }
            $keep = [Math]::Min($expected.Length-1,$chunk.Length)
            $tail = $chunk.Substring($chunk.Length-$keep)
        }
        return $false
    } finally { $stream.Dispose() }
}
