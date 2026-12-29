$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$Work = Join-Path $env:LOCALAPPDATA 'WID'
$SdkRoot = Join-Path $Work 'dotnet'
$BuildRoot = Join-Path $Work 'build'
$TempPublish = Join-Path $Work 'publish'
$Log = Join-Path $Work 'kurulum.log'
$AppDir = Join-Path $Root 'bin\App'
$Script = Join-Path $Work 'dotnet-install.ps1'
# Decode native dotnet output as UTF-8, including Turkish usernames and messages.
try {
    [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
    $OutputEncoding = [Console]::OutputEncoding
} catch { }
$Architecture = if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64') { 'arm64' } else { 'x64' }
$Rid = "win-$Architecture"

function Say([string]$Message) { Write-Host "`n[Windows ISO Downloader] $Message" -ForegroundColor Cyan }
# Read literal project resource paths instead of relying on source extensions alone.
# Keep app.manifest mandatory: it carries the existing DPI and privilege settings.
function Get-BuildSourceFiles([string]$SourceRoot) {
    $project = Join-Path $SourceRoot 'WindowsISODownloader.csproj'
    if (-not (Test-Path -LiteralPath $project -PathType Leaf)) { throw 'Kaynak dosya eksik: WindowsISODownloader.csproj' }
    [xml]$definition = Get-Content -LiteralPath $project -Raw
    $required = @('WindowsISODownloader.csproj', 'app.manifest', 'App.xaml', 'App.xaml.cs',
        'MainWindow.xaml', 'MainWindow.xaml.cs', 'AboutWindow.xaml', 'AboutWindow.xaml.cs',
        'DownloadManagerWindow.xaml', 'DownloadManagerWindow.xaml.cs',
        'SettingsWindow.xaml', 'SettingsWindow.xaml.cs', 'MainWindow.Settings.cs',
        'SystemToolsWindow.xaml', 'SystemToolsWindow.xaml.cs', 'WindowsToolProcess.cs', 'IsoMetadata.cs',
        'SystemCompatibility.cs', 'ParallelRangeDownload.cs', 'UpdateInstaller.cs', 'UpdateTransaction.cs', 'UpdatePackage.cs', 'UpdateTrust.json', 'Strings.resx', 'Strings.en.resx',
        'Fido.ps1', 'FIDO-LICENSE.txt', 'Office-Kur.template.ps1')
    foreach ($node in $definition.SelectNodes('/Project/PropertyGroup/ApplicationManifest | /Project/PropertyGroup/ApplicationIcon | /Project/ItemGroup/Resource[@Include] | /Project/ItemGroup/EmbeddedResource[@Include]')) {
        $relative = if ($node.HasAttribute('Include')) { $node.GetAttribute('Include') } else { $node.InnerText }
        $relative = $relative.Trim()
        if ([string]::IsNullOrWhiteSpace($relative) -or [IO.Path]::IsPathRooted($relative) -or
            $relative -match '(^|[\\/])\.\.([\\/]|$)' -or $relative -match '[$*?;]') {
            throw "Desteklenmeyen proje kaynak yolu: $relative"
        }
        $required += $relative
    }
    $sourceFiles = @(Get-ChildItem -LiteralPath $SourceRoot -File | Where-Object {
        $_.Extension -in @('.cs', '.xaml', '.csproj', '.resx', '.manifest', '.props', '.targets')
    } | ForEach-Object { $_.Name })
    # Retain the previous installer behaviour of copying all packaged Assets.
    $assetFiles = @()
    $assets = Join-Path $SourceRoot 'Assets'
    if (Test-Path -LiteralPath $assets -PathType Container) {
        $assetBase = (Get-Item -LiteralPath $assets).FullName
        $assetFiles = @(Get-ChildItem -LiteralPath $assets -Recurse -File | ForEach-Object {
            Join-Path 'Assets' ($_.FullName.Substring($assetBase.Length + 1))
        })
    }
    $files = @(($sourceFiles + $required + $assetFiles) | Sort-Object -Unique)
    foreach ($name in $files) {
        if (-not (Test-Path -LiteralPath (Join-Path $SourceRoot $name) -PathType Leaf)) {
            throw "Kaynak dosya eksik: $name"
        }
    }
    return $files
}
function Copy-BuildSourceFiles([string]$SourceRoot, [string]$Destination, [string[]]$Files) {
    # Validate all inputs before copying; check every output before launching dotnet.
    foreach ($name in $Files) {
        if (-not (Test-Path -LiteralPath (Join-Path $SourceRoot $name) -PathType Leaf)) {
            throw "Kaynak dosya eksik: $name"
        }
    }
    foreach ($name in $Files) {
        $source = Join-Path $SourceRoot $name
        $target = Join-Path $Destination $name
        $parent = Split-Path -Parent $target
        New-Item -ItemType Directory -Path $parent -Force | Out-Null
        Copy-Item -LiteralPath $source -Destination $target -Force -ErrorAction Stop
        if (-not (Test-Path -LiteralPath $target -PathType Leaf) -or
            (Get-Item -LiteralPath $source).Length -ne (Get-Item -LiteralPath $target).Length) {
            throw "Derleme klasorunde eksik veya hatali dosya: $name"
        }
    }
}
function HasSdk8([string]$Exe) {
    if (-not (Test-Path -LiteralPath $Exe -PathType Leaf)) { return $false }
    try {
        $list = & $Exe --list-sdks 2>$null
        if ($LASTEXITCODE -ne 0) { return $false }
        $healthy = $false
        foreach ($line in $list) {
            if ($line -notmatch '^(8\.\d+\.\d+)\s+\[(.+)\]') { continue }
            $sdk = Join-Path $Matches[2] $Matches[1]
            $required = @('MSBuild.dll', 'Roslyn\bincore\csc.dll', 'Sdks\Microsoft.NET.Sdk\targets\Microsoft.NET.Sdk.targets')
            $complete = $true
            foreach ($relative in $required) {
                $file = Join-Path $sdk $relative
                if (-not (Test-Path -LiteralPath $file -PathType Leaf) -or (Get-Item -LiteralPath $file).Length -eq 0) { $complete = $false; break }
            }
            if ($complete) { $healthy = $true; break }
        }
        if (-not $healthy) { return $false }
        & $Exe msbuild -nologo -version 2>$null | Out-Null
        return ($LASTEXITCODE -eq 0)
    } catch { return $false }
}
function Install-Sdk {
    Say "Resmi .NET 8 SDK, kisa bir yola kuruluyor: $SdkRoot"
    if (Test-Path -LiteralPath $SdkRoot) { Remove-Item -LiteralPath $SdkRoot -Force -Recurse }
    New-Item -ItemType Directory -Path $SdkRoot -Force | Out-Null
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    Invoke-WebRequest -Uri 'https://dot.net/v1/dotnet-install.ps1' -OutFile $Script -UseBasicParsing
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $Script -Channel 8.0 -Quality GA -Architecture $Architecture -InstallDir $SdkRoot -NoPath | Out-Host
    if ($LASTEXITCODE -ne 0) { throw '.NET SDK kurulumu tamamlanamadi. Yukaridaki indirme hatasini kontrol edin.' }
    $exe = Join-Path $SdkRoot 'dotnet.exe'
    if (-not (HasSdk8 $exe)) { throw 'Kurulum sonunda .NET 8 SDK listelenmedi.' }
    return $exe
}
function Publish-App([string]$Exe, [string[]]$Files) {
    Say "Derleme baslatiliyor ($Rid): $Exe"
    if (Test-Path -LiteralPath $BuildRoot) { Remove-Item -LiteralPath $BuildRoot -Recurse -Force }
    if (Test-Path -LiteralPath $TempPublish) { Remove-Item -LiteralPath $TempPublish -Recurse -Force }
    New-Item -ItemType Directory -Path $BuildRoot -Force | Out-Null
    Copy-BuildSourceFiles -SourceRoot $Root -Destination $BuildRoot -Files $Files
    Say "$($Files.Count) kaynak ve proje dosyasi dogrulandi; app.manifest yerinde."

    $project = Join-Path $BuildRoot 'WindowsISODownloader.csproj'
    & $Exe publish $project -c Release -r $Rid --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $TempPublish 2>&1 | Tee-Object -FilePath $Log | Out-Host
    if ($LASTEXITCODE -ne 0) { return $false }
    return (Test-Path -LiteralPath (Join-Path $TempPublish 'Windows ISO Downloader.exe') -PathType Leaf)
}

try {
    if (-not [Environment]::Is64BitOperatingSystem) { throw 'Bu paket 64-bit Windows gerektirir.' }
    $sources = @(Get-BuildSourceFiles -SourceRoot $Root)
    New-Item -ItemType Directory -Path $Work -Force | Out-Null
    Say 'Sistemde .NET 8 SDK ve temel derleme dosyalari kontrol ediliyor...'
    $system = Get-Command dotnet.exe -ErrorAction SilentlyContinue
    $exe = if ($system -and (HasSdk8 $system.Source)) { $system.Source } else { $null }
    $local = Join-Path $SdkRoot 'dotnet.exe'
    if (-not $exe) {
        if (HasSdk8 $local) { $exe = $local } else { Say 'Yerel SDK eksik veya saglik kontrolu basarisiz; yeniden kuruluyor...'; $exe = Install-Sdk }
    }
    $ok = Publish-App -Exe $exe -Files $sources
    if (-not $ok) { throw "Derleme basarisiz. Ayrintilar: $Log" }
    New-Item -ItemType Directory -Path $AppDir -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $TempPublish 'Windows ISO Downloader.exe') -Destination (Join-Path $AppDir 'Windows ISO Downloader.exe') -Force
    foreach ($name in @('Fido.ps1', 'FIDO-LICENSE.txt')) { Copy-Item -LiteralPath (Join-Path $Root $name) -Destination (Join-Path $AppDir $name) -Force }
    Copy-Item -LiteralPath (Join-Path $Root 'Assets\Fonts\OFL.txt') -Destination (Join-Path $AppDir 'INTER-OFL.txt') -Force
    [IO.File]::WriteAllText((Join-Path $AppDir 'wid.cmd'), "@echo off`r`n`"%~dp0Windows ISO Downloader.exe`" %*`r`nexit /b %errorlevel%`r`n", [Text.Encoding]::ASCII)
    try {
        $desktop = [Environment]::GetFolderPath('DesktopDirectory')
        if ($desktop -and (Test-Path -LiteralPath $desktop)) {
            $shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path $desktop 'Windows ISO Downloader.lnk'))
            $shortcut.TargetPath = Join-Path $AppDir 'Windows ISO Downloader.exe'
            $shortcut.WorkingDirectory = $AppDir
            $shortcut.IconLocation = (Join-Path $AppDir 'Windows ISO Downloader.exe') + ',0'
            $shortcut.Save()
            Say 'Masaustu kisayolu olusturuldu.'
        }
    } catch { Write-Warning "Masaustu kisayolu olusturulamadi: $($_.Exception.Message)" }
    Say 'EXE olusturuldu; uygulama aciliyor...' 
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $Root 'Baslat.ps1')
    if ($LASTEXITCODE -ne 0) { throw 'EXE olusturuldu fakat program acilamadi. Yukaridaki hata gunlugunu kontrol edin.' }
    exit 0
} catch {
    Write-Host "`nHATA: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "Derleme gunlugu (varsa): $Log" -ForegroundColor Yellow
    exit 1
}
