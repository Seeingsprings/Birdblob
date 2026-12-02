param([string]$Dotnet = 'dotnet', [string]$OutputDirectory = '')
$ErrorActionPreference = 'Stop'
$previewRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$previewOut = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) } else { Join-Path $previewRoot 'output/native-preview' }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
& $Dotnet publish (Join-Path $PSScriptRoot 'Birdblob.Windows.csproj') -c Release -r win-x64 --self-contained true -o $previewOut '-p:PublishSingleFile=true' '-p:IncludeNativeLibrariesForSelfExtract=true' '-p:DebugType=None' --nologo
if ($LASTEXITCODE -ne 0) { throw "Native preview publish failed ($LASTEXITCODE)." }
Copy-Item -LiteralPath (Join-Path $previewRoot 'LICENSE') -Destination (Join-Path $previewOut 'LICENSE.Birdblob.txt')
Copy-Item -LiteralPath (Join-Path $previewRoot 'THIRD-PARTY-NOTICES.md') -Destination $previewOut
Copy-Item -LiteralPath (Join-Path $previewRoot 'ASSETS.md') -Destination $previewOut
Get-FileHash -LiteralPath (Join-Path $previewOut 'Birdblob.NativePreview.exe') -Algorithm SHA256
