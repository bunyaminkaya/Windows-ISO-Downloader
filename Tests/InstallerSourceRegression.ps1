param([string]$StagePath)
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot '../WindowsISODownloader'
$tokens = $null; $errors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile((Join-Path $source 'Kurulum.ps1'), [ref]$tokens, [ref]$errors)
if ($errors.Count) { throw ($errors | Out-String) }

# Use the actual installer functions; do not run its SDK install or app launch.
foreach ($functionName in @('Get-BuildSourceFiles', 'Copy-BuildSourceFiles')) {
    $node = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $functionName }, $true)
    if (-not $node) { throw "Missing installer function: $functionName" }
    Invoke-Expression $node.Extent.Text
}

$work = Join-Path ([IO.Path]::GetTempPath()) ('wid-installer-' + [guid]::NewGuid().ToString('N'))
$fixture = Join-Path $work 'Bünyamin KAYA kaynak'
$build = Join-Path $work 'Bünyamin KAYA derleme'
New-Item -ItemType Directory -Path $work -Force | Out-Null
try {
    $files = @(Get-BuildSourceFiles -SourceRoot $source)
    if ('app.manifest' -notin $files) { throw 'Manifest missing from installer source list.' }
    Copy-BuildSourceFiles -SourceRoot $source -Destination $fixture -Files $files
    $fixtureFiles = @(Get-BuildSourceFiles -SourceRoot $fixture)
    Copy-BuildSourceFiles -SourceRoot $fixture -Destination $build -Files $fixtureFiles
    foreach ($name in $files) {
        $from = Join-Path $source $name
        $to = Join-Path $build $name
        if (-not (Test-Path -LiteralPath $to -PathType Leaf)) { throw "Staged file missing: $name" }
        if ((Get-FileHash -LiteralPath $from).Hash -ne (Get-FileHash -LiteralPath $to).Hash) {
            throw "Staged file differs from source: $name"
        }
    }
    [xml]$manifest = Get-Content -LiteralPath (Join-Path $build 'app.manifest') -Raw
    if ($manifest.DocumentElement.LocalName -ne 'assembly') { throw 'Staged manifest is not valid assembly XML.' }

    # Test that each missing mandatory input is reported before invoking dotnet.
    foreach ($name in @('app.manifest', 'SystemToolsWindow.xaml', 'SettingsWindow.xaml', 'SettingsWindow.xaml.cs', 'MainWindow.Settings.cs', 'ParallelRangeDownload.cs', 'UpdateInstaller.cs', 'UpdateTransaction.cs', 'UpdatePackage.cs', 'UpdateDiscovery.cs', 'UpdateMetadata.cs', 'UpdateTrust.json', 'Assets\WindowsISODownloader.ico', 'Office-Kur.template.ps1', 'Strings.resx', 'Assets\Fonts\Inter_400Regular.ttf', 'Assets\Fonts\OFL.txt')) {
        $path = Join-Path $fixture $name
        $backup = $path + '.bak'
        Move-Item -LiteralPath $path -Destination $backup
        try {
            $rejected = $false
            try { $null = Get-BuildSourceFiles -SourceRoot $fixture }
            catch { if ($_.Exception.Message -like '*Kaynak dosya eksik:*' -and $_.Exception.Message -like ('*' + $name + '*')) { $rejected = $true } else { throw } }
            if (-not $rejected) { throw "Missing mandatory source accepted: $name" }
        } finally { Move-Item -LiteralPath $backup -Destination $path }
    }
    "PASS: $($files.Count) files staged byte-for-byte; manifest, resources and paths with Turkish characters/spaces; missing mandatory inputs rejected."
    if ($StagePath) {
        if (Test-Path -LiteralPath $StagePath) { throw "Requested staging directory already exists: $StagePath" }
        Copy-BuildSourceFiles -SourceRoot $source -Destination $StagePath -Files $files
    }
} finally {
    Remove-Item -LiteralPath $work -Recurse -Force
}
