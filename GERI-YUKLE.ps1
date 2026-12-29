param([Parameter(Mandatory=$true)][string]$UpdateStage)
$ErrorActionPreference = 'Stop'
$stage = Get-Item -LiteralPath $UpdateStage
if (-not $stage.PSIsContainer -or $stage.Name -notmatch '^\.wid-update-[0-9a-f]{32}$') { throw 'Invalid recovery folder.' }
$root = $stage.Parent.FullName
foreach ($p in @($stage.FullName,$root,(Join-Path $stage.FullName 'backup'))) {
    $item = Get-Item -LiteralPath $p
    if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Recovery through a redirected path is not allowed.' }
}
if (Get-Process -Name 'Windows ISO Downloader','wid-update-worker' -ErrorAction SilentlyContinue) {
    throw 'Close Windows ISO Downloader and its updater before recovery.'
}
$journal = @(Get-Content -LiteralPath (Join-Path $stage.FullName 'journal.json') -Raw | ConvertFrom-Json)
$allowed = @('Windows ISO Downloader.exe','Fido.ps1','FIDO-LICENSE.txt','INTER-OFL.txt')
if ($journal.Count -eq 1 -and $journal[0].Name -ceq 'Windows ISO Downloader.exe') { $allowed = @('Windows ISO Downloader.exe') }
if ($journal.Count -ne $allowed.Count) { throw 'Invalid recovery journal.' }
$checked = @()
foreach ($name in $allowed) {
    $entries = @($journal | Where-Object { $_.Name -ceq $name })
    if ($entries.Count -ne 1) { throw 'Invalid journal file name.' }
    $row = $entries[0]
    if ($row.NewHash -notmatch '^[a-fA-F0-9]{64}$' -or ($null -ne $row.OldHash -and $row.OldHash -notmatch '^[a-fA-F0-9]{64}$')) { throw 'Invalid recovery hash.' }
    if ($name -eq 'Windows ISO Downloader.exe' -and -not $row.OldHash) { throw 'Missing original executable.' }
    $target = Join-Path $root $name
    $saved = Join-Path (Join-Path $stage.FullName 'backup') $name
    $current = $null
    if (Test-Path -LiteralPath $target) {
        $item = Get-Item -LiteralPath $target
        if ($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Unsafe recovery target.' }
        $current = (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash
        if ($current -ne $row.NewHash -and $current -ne $row.OldHash) { throw "File changed outside updater: $name" }
    }
    if ($row.OldHash) {
        $backup = Get-Item -LiteralPath $saved
        if ($backup.PSIsContainer -or ($backup.Attributes -band [IO.FileAttributes]::ReparsePoint) -or (Get-FileHash -LiteralPath $saved -Algorithm SHA256).Hash -ne $row.OldHash) { throw "Bad recovery backup: $name" }
    }
    $checked += [pscustomobject]@{ Name=$name; Old=$row.OldHash; Current=$current; Target=$target; Backup=$saved }
}
$answer = Read-Host 'Restore the previous verified application files? Type YES to continue'
if ($answer -cne 'YES') { return }
foreach ($row in $checked) {
    if ($row.Old -eq $row.Current) { continue }
    if ($row.Old) {
        $tmp = Join-Path $stage.FullName ('manual-restore-'+[guid]::NewGuid().ToString('N'))
        [IO.File]::Copy($row.Backup,$tmp,$false)
        if (Test-Path -LiteralPath $row.Target) { [IO.File]::Replace($tmp,$row.Target,$null,$false) }
        else { [IO.File]::Move($tmp,$row.Target) }
        if ((Get-FileHash -LiteralPath $row.Target -Algorithm SHA256).Hash -ne $row.Old) { throw 'Recovery verification failed.' }
    } elseif (Test-Path -LiteralPath $row.Target) {
        Remove-Item -LiteralPath $row.Target -Force
    }
}
Write-Host 'Recovery finished. Backup retained; open Windows ISO Downloader.exe manually.' -ForegroundColor Green
