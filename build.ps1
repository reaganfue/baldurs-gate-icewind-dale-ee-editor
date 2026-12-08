$ErrorActionPreference = 'Stop'
$launcher = Join-Path $PSScriptRoot '啟動修改器.cmd'
$output = Join-Path $PSScriptRoot '柏德之門與冰風之谷修改器.exe'

& $launcher '--build-only' | Out-Host
if ($LASTEXITCODE -ne 0) { throw "C# compilation failed ($LASTEXITCODE)" }
Get-Item -LiteralPath $output | Select-Object FullName,Length
