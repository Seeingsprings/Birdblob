param(
    [Parameter(Mandatory)][string]$Dotnet,
    [Parameter(Mandatory)][string]$Vpk,
    [Parameter(Mandatory)][string]$OutputDirectory
)
$ErrorActionPreference = 'Stop'
$target = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $target) { throw 'Choose a new directory for login QA.' }
$portable = Join-Path $target 'portable'
$installer = Join-Path $target 'installer'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$project = [xml](Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'Birdblob.Windows.csproj'))
$version = $project.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
& (Join-Path $PSScriptRoot 'publish-preview.ps1') -Dotnet $Dotnet -OutputDirectory $portable -StartupLoginQa
& $Vpk --skip-updates pack --packId 'Birdblob.StartupLoginQA' --packTitle 'Birdblob Startup Login QA' `
    --packAuthors 'Birdblob' --packVersion $version --runtime win-x64 --channel win-x64 --delta None --noPortable `
    --mainExe 'Birdblob.NativePreview.exe' --icon (Join-Path $repo 'assets/icons/icon.ico') `
    --packDir $portable --outputDir $installer --shortcuts StartMenuRoot
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath (Join-Path $installer 'Birdblob.StartupLoginQA-win-x64-Setup.exe'))) {
    throw 'Could not create the local QA installer.'
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'test-startup-login.cmd'), (Join-Path $PSScriptRoot 'test-startup-login.ps1') -Destination $target
Write-Host "Login QA bundle: $target"
