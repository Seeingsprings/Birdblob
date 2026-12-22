param(
    [string]$Dotnet = 'dotnet', [string]$OutputDirectory = '', [switch]$SparrowPreview,
    [string]$Version = '', [switch]$UpdateQa, [switch]$LocalTest, [switch]$StartupLoginQa, [switch]$ReminderPreview
)
$ErrorActionPreference = 'Stop'
$previewRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$previewOut = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) } else { Join-Path $previewRoot 'output/native-preview' }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$previewFlag = if ($SparrowPreview) { '-p:SparrowPreview=true' } else { '-p:SparrowPreview=false' }
if ($SparrowPreview -and $UpdateQa) { throw "Update QA is separate from Sparrow Preview." }
if ($ReminderPreview -and (!$OutputDirectory -or $Version -or $SparrowPreview -or $UpdateQa -or $LocalTest -or $StartupLoginQa)) {
    throw 'Use -ReminderPreview by itself with a fresh -OutputDirectory and no version override.'
}
if ($ReminderPreview -and (Test-Path -LiteralPath $previewOut)) {
    throw "Choose a new directory for the reminder preview: $previewOut"
}
if ($StartupLoginQa -and ($SparrowPreview -or $UpdateQa -or $LocalTest -or !$OutputDirectory -or $Version)) {
    throw 'Use -StartupLoginQa by itself with a separate -OutputDirectory and no version override.'
}
$updateFlag = if ($UpdateQa) { '-p:BirdblobUpdateQa=true' } else { '-p:BirdblobUpdateQa=false' }
$startupFlag = if ($StartupLoginQa) { '-p:BirdblobStartupLoginQa=true' } else { '-p:BirdblobStartupLoginQa=false' }
if ($LocalTest -and ($SparrowPreview -or $UpdateQa -or !$OutputDirectory -or $Version -notmatch '^\d+\.\d+\.\d+-dev\..+$')) {
    throw 'Use -LocalTest with a separate -OutputDirectory and a dev version (such as 0.10.0-dev.feather-talk).'
}
if ((Test-Path -LiteralPath (Join-Path $previewOut 'Birdblob.NativePreview.exe')) -or
    ($LocalTest -and (Test-Path -LiteralPath (Join-Path $previewOut 'Birdblob.exe')))) {
    throw 'Choose a new output directory to avoid mixing Birdblob executables.'
}
$testFlags = @('-p:BirdblobLocalPreview=false')
if ($LocalTest -or $ReminderPreview) { $testFlags = @('-p:BirdblobLocalPreview=true', '-p:EnableCompressionInSingleFile=true') }
$testFlags += if ($ReminderPreview) { '-p:BirdblobReminderPreview=true' } else { '-p:BirdblobReminderPreview=false' }
$versionArgs = @()
if ($Version) { $versionArgs += "-p:Version=$Version" }
& $Dotnet publish (Join-Path $PSScriptRoot 'Birdblob.Windows.csproj') -c Release -r win-x64 --self-contained true -o $previewOut '-p:PublishSingleFile=true' '-p:IncludeNativeLibrariesForSelfExtract=true' '-p:DebugType=None' $previewFlag $updateFlag $startupFlag @testFlags @versionArgs --nologo
if ($LASTEXITCODE -ne 0) { throw "Native preview publish failed ($LASTEXITCODE)." }
if ($ReminderPreview) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'reminder-preview-feed.json') -Destination $previewOut
}
Copy-Item -LiteralPath (Join-Path $previewRoot 'LICENSE') -Destination (Join-Path $previewOut 'LICENSE.Birdblob.txt')
Copy-Item -LiteralPath (Join-Path $previewRoot 'THIRD-PARTY-NOTICES.md') -Destination $previewOut
Copy-Item -LiteralPath (Join-Path $previewRoot 'ASSETS.md') -Destination $previewOut
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'licenses/Velopack-LICENSE.txt') -Destination $previewOut
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'licenses/lunar-csharp-LICENSE.txt') -Destination $previewOut
$assets = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'obj/project.assets.json') | ConvertFrom-Json -AsHashtable
$downloads = $assets.project.frameworks.Values | ForEach-Object { $_.downloadDependencies }
foreach ($runtime in @('Microsoft.NETCore.App.Runtime.win-x64', 'Microsoft.WindowsDesktop.App.Runtime.win-x64')) {
    $dependency = $downloads | Where-Object { $_.name -eq $runtime } | Select-Object -First 1
    if (!$dependency -or $dependency.version -notmatch '^\[([^,]+),') {
        throw "Could not find the restored version of $runtime."
    }
    $packagePath = Join-Path $runtime.ToLowerInvariant() $Matches[1]
    $package = $assets.packageFolders.Keys | ForEach-Object { Join-Path $_ $packagePath } |
        Where-Object { Test-Path -LiteralPath $_ -PathType Container } | Select-Object -First 1
    if (!$package) { throw "Could not find the restored package $packagePath." }
    $notices = Get-ChildItem -LiteralPath $package -File | Where-Object Name -match '^(LICENSE(\.TXT)?|THIRD-PARTY-NOTICES\.TXT)$'
    if (!$notices) { throw "No license files in $packagePath." }
    $target = Join-Path $previewOut "dotnet-licenses/$runtime"
    New-Item -ItemType Directory -Path $target -Force | Out-Null
    Copy-Item -LiteralPath $notices.FullName -Destination $target
}
Get-FileHash -LiteralPath (Join-Path $previewOut 'Birdblob.exe') -Algorithm SHA256
