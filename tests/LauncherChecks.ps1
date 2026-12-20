# Run on Windows with NTFS. Only generated fixtures under a unique temporary root are marked.
$ErrorActionPreference = 'Stop'
$work = Join-Path ([IO.Path]::GetTempPath()) ("LauncherChecks-" + [Guid]::NewGuid().ToString('N'))
$root = Join-Path $work "修改器 [test] & O'Brien!"
$source = Join-Path $root 'src'
$tools = Join-Path $root 'tools\subfolder'
$outside = Join-Path $work 'outside'
foreach ($dir in $source, $tools, $outside) { [void][IO.Directory]::CreateDirectory($dir) }
Write-Host "Fixture $work"
$cmd = Join-Path $root '啟動修改器.cmd'
$exe = Join-Path $root '柏德之門與冰風之谷修改器.exe'
$ran = Join-Path $root 'launched.txt'
$program = Join-Path $source 'Program.cs'
$item = Join-Path $tools 'sample [1].txt'
$control = Join-Path $outside 'control.txt'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot '..\啟動修改器.cmd') -Destination $cmd

function Set-DownloadMark($path) {
    Set-Content -LiteralPath $path -Stream Zone.Identifier -Encoding Ascii -Value '[ZoneTransfer]', 'ZoneId=3'
    if (!(Test-DownloadMark $path)) { throw "Cannot set marker on $path" }
}
function Test-DownloadMark($path) {
    return (Get-Item -LiteralPath $path -Stream * -Force).Stream -contains 'Zone.Identifier'
}
function Assert-FileScope {
    if (!(Test-DownloadMark $control)) { throw 'Modified a file outside the editor folder' }
    if ((Get-FileHash -LiteralPath $item).Hash -ne $hash) { throw 'File content changed' }
    if ((Get-Content -LiteralPath $item -Stream Note) -ne 'keep') { throw 'Other stream changed' }
}

[IO.File]::WriteAllText($item, 'untouched')
[IO.File]::WriteAllText($control, 'outside')
Set-Content -LiteralPath $item -Stream Note -Value 'keep'
$hash = (Get-FileHash -LiteralPath $item).Hash
New-Item -ItemType Junction -Path (Join-Path $root 'linked') -Target $outside | Out-Null
New-Item -ItemType HardLink -Path (Join-Path $root 'alias.txt') -Target $control | Out-Null
Set-DownloadMark $control
Set-DownloadMark $item

Push-Location -LiteralPath $outside
try {
    & $cmd --build-only
    if ($LASTEXITCODE -eq 0 -or !(Test-DownloadMark $item)) { throw 'An incomplete package was processed' }
    Write-Host 'PASS incomplete package'

    $invalid = Join-Path $work 'invalid'
    [void][IO.Directory]::CreateDirectory((Join-Path $invalid 'src\Program.cs'))
    $invalidCmd = Join-Path $invalid '啟動修改器.cmd'
    Copy-Item -LiteralPath $cmd -Destination $invalidCmd
    Set-DownloadMark $invalidCmd
    & $invalidCmd --build-only
    if ($LASTEXITCODE -eq 0 -or !(Test-DownloadMark $invalidCmd)) { throw 'Treated a directory as Program.cs' }
    Write-Host 'PASS directory with a source file name'

    # A worktree can have a .git file rather than a directory.
    $git = Join-Path $root '.git'
    [IO.File]::WriteAllText($git, 'fixture')
    Set-DownloadMark $git

    # A tiny editor substitute records whether the launcher actually starts it.
    [IO.File]::WriteAllText($program, 'class Program { static void Main() { System.IO.File.WriteAllText("launched.txt","started"); } }')
    if ($PSVersionTable.PSVersion.Major -ge 7) {
        # .NET Framework does not support opening named streams via File.Open.
        $lock = [IO.File]::Open($item + ':Zone.Identifier', 'Open', 'Read', 'None')
        try {
            & $cmd --build-only
            $code = $LASTEXITCODE
        } finally {
            $lock.Dispose()
        }
        if ($code -eq 0 -or !(Test-DownloadMark $item) -or (Test-Path -LiteralPath $exe)) {
            throw 'Build continued despite a locked download mark'
        }
        Write-Host 'PASS locked marker stops build'
    }

    foreach ($path in $cmd, $program) { Set-DownloadMark $path }
    & $cmd --build-only
    if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $exe) -or (Test-Path -LiteralPath $ran)) {
        throw 'Build-only failed or started the editor'
    }
    Assert-FileScope
    $marked = @($cmd, $program, $item | Where-Object { Test-DownloadMark $_ })
    if ($marked.Count) { throw "Download marks remain after build-only: $marked" }
    if (!(Test-DownloadMark $git)) { throw 'Changed a Git worktree pointer' }
    Write-Host 'PASS recursive unblocking, external links, streams and build-only'

    & $cmd --build-only
    if ($LASTEXITCODE -ne 0) { throw 'Repeated build failed' }
    Assert-FileScope
    Write-Host 'PASS repeated build without download marks'

    [IO.File]::WriteAllText($program, 'must not recompile')
    foreach ($path in $exe, $item) { Set-DownloadMark $path }
    & $cmd
    if ($LASTEXITCODE -ne 0) { throw 'Launch failed' }
    for ($i = 0; $i -lt 100 -and !(Test-Path -LiteralPath $ran); $i++) { Start-Sleep -Milliseconds 100 }
    if (!(Test-Path -LiteralPath $ran) -or (Test-DownloadMark $exe) -or (Test-DownloadMark $item)) {
        throw 'Existing EXE did not launch with download marks removed'
    }
    Assert-FileScope
    Write-Host 'PASS existing EXE, caller directory and nested file'
} finally {
    Pop-Location
}
