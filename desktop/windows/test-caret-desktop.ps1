param(
    [Parameter(Mandatory)][string]$OutputDirectory,
    [ValidateSet('Notepad', 'Chrome', 'Edge', 'Word')][string[]]$Apps = @('Notepad', 'Chrome', 'Edge', 'Word')
)
$ErrorActionPreference = 'Stop'
$outputPath = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $outputPath) { throw 'Choose a new test directory.' }
New-Item -ItemType Directory -Path $outputPath | Out-Null
$marker = 'BirdblobCaretQA-' + [guid]::NewGuid().ToString('N').Substring(0, 8)

function AppPath([string]$Name) {
    foreach ($hive in @('HKCU:', 'HKLM:')) {
        $key = Join-Path $hive "SOFTWARE/Microsoft/Windows/CurrentVersion/App Paths/$Name.exe"
        if (Test-Path -LiteralPath $key) {
            $path = (Get-Item -LiteralPath $key).GetValue('')
            if ($path -and (Test-Path -LiteralPath $path -PathType Leaf)) { return $path }
        }
    }
    $command = Get-Command "$Name.exe" -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }
    throw "Could not locate $Name."
}

function FindFixture([string]$ProcessName, [string]$Title) {
    @(Get-Process -Name $ProcessName -ErrorAction SilentlyContinue | Where-Object {
        $_.MainWindowHandle -ne 0 -and $_.MainWindowTitle -like "*$Title*"
    })
}

$results = foreach ($app in $Apps) {
    $case = Join-Path $outputPath $app
    New-Item -ItemType Directory -Path $case | Out-Null
    $name = @{Notepad='notepad'; Chrome='chrome'; Edge='msedge'; Word='winword'}[$app]
    $title = "$marker-$app"
    try {
        $path = AppPath $name
        $arguments = switch ($app) {
            'Notepad' {
                $file = Join-Path $case "$title.txt"
                Set-Content -LiteralPath $file -Value (@('') * 16 + '      Birdblob QA text for caret movement')
                @("`"$file`"")
            }
            'Word' {
                $file = Join-Path $case "$title.rtf"
                Set-Content -LiteralPath $file -Value ('{\rtf1\ansi\fs32 ' + ('\par ' * 8) + '\tab Birdblob QA text for caret movement.}') -NoNewline -Encoding ascii
                @('/n', "`"$file`"")
            }
            default {
                $file = Join-Path $case "$title.html"
                Set-Content -LiteralPath $file -Encoding utf8 -Value @"
<!doctype html><meta charset="utf-8"><title>$title</title>
<input autofocus value="Birdblob QA text for caret movement" style="margin:330px 190px 0;width:480px;font:24px sans-serif">
<input aria-label="Empty test field" style="display:block;margin:20px 190px;width:480px;font:24px sans-serif">
<textarea aria-label="Multiline test field" style="display:block;margin:20px 190px;width:480px;font:24px sans-serif">First line of Birdblob QA text
Second line of Birdblob QA text</textarea>
<script>const editor=document.querySelector("input");editor.focus();editor.setSelectionRange(10,10);</script>
"@
                $browserProfile = Join-Path $case 'browser-profile'
                $mode = if ($app -eq 'Edge') { '--guest' } else { '--incognito' }
                @("--user-data-dir=`"$browserProfile`"", $mode, '--no-first-run', '--no-default-browser-check',
                    '--disable-background-mode', ([uri]$file).AbsoluteUri)
            }
        }
        Start-Process -FilePath $path -ArgumentList $arguments
        $deadline = [DateTime]::UtcNow.AddSeconds(25)
        do {
            $fixtures = @(FindFixture $name $title)
            if ($fixtures.Count -eq 1) { break }
            Start-Sleep -Milliseconds 250
        } while ([DateTime]::UtcNow -lt $deadline)
        if ($fixtures.Count -ne 1) { throw 'The isolated test window did not open.' }
        [pscustomobject]@{ app = $app; title = $title; window = $fixtures[0].MainWindowHandle.ToInt64(); output = $case }
    }
    catch { [pscustomobject]@{ app = $app; error = $_.Exception.Message } }
}
$results | ConvertTo-Json -Depth 6 -AsArray | Set-Content -LiteralPath (Join-Path $outputPath 'caret-desktop-windows.json') -Encoding utf8
$results | ConvertTo-Json -Depth 6 -AsArray
if (@($results | Where-Object error).Count -ne 0) { exit 1 }
