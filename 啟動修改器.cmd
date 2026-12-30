@echo off
setlocal EnableExtensions DisableDelayedExpansion

set "editor_codepage="
for /f "tokens=2 delims=:" %%C in ('chcp') do for /f %%D in ("%%C") do set "editor_codepage=%%D"
chcp 65001 >nul

set "editor_root=%~dp0"
set "editor_exe=%editor_root%柏德之門與冰風之谷修改器.exe"
set "editor_mode=%~1"

set "editor_entry=%editor_root%src\Program.cs"
if /i not "%editor_mode%"=="--build-only" if exist "%editor_exe%" set "editor_entry=%editor_exe%"
if not exist "%editor_entry%" goto build

rem Use the launcher's directory even when called from a different working directory.
rem Walk one level at a time so Windows PowerShell never descends into junctions.
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -Command ^
    "$ErrorActionPreference = 'Stop';" ^
    "function Unblock-EditorFolder($folder) {" ^
    "    foreach ($entry in Get-ChildItem -LiteralPath $folder -Force) {" ^
    "        if ($entry.Name -eq '.git' -or ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint)) { continue }" ^
    "        if ($entry.PSIsContainer) { Unblock-EditorFolder $entry.FullName; continue }" ^
    "        if ($entry.LinkType) { continue }" ^
    "        Unblock-File -LiteralPath $entry.FullName;" ^
    "        if ((Get-Item -LiteralPath $entry.FullName -Force -Stream *).Stream -contains 'Zone.Identifier') {" ^
    "            throw ('Download mark still present on ' + $entry.FullName)" ^
    "        }" ^
    "    }" ^
    "};" ^
    "$root = Get-Item -LiteralPath $env:editor_root -Force;" ^
    "if (-not $root.Parent -or ($root.Attributes -band [IO.FileAttributes]::ReparsePoint)) { exit 1 };" ^
    "$entry = Get-Item -LiteralPath $env:editor_entry -Force;" ^
    "if ($entry.PSIsContainer -or $entry.LinkType -or ($entry.Directory.Attributes -band [IO.FileAttributes]::ReparsePoint)) { exit 1 };" ^
    "Unblock-EditorFolder $root.FullName"
if errorlevel 1 (
    echo 無法解除下載標記。請關閉占用檔案的程式，或確認 ZIP 來源可信後解除封鎖，再解壓到獨立的新資料夾。
    echo Couldn't unblock the files. Close apps using them, verify the ZIP is trusted, then unblock and extract it to a new folder.
    goto failure
)

if /i "%editor_mode%"=="--build-only" goto build
if exist "%editor_exe%" goto launch

:build
if not exist "%editor_root%src\Program.cs" (
    echo 找不到修改器原始碼。請先完整解壓 GitHub 下載的 ZIP。
    echo Editor source files missing. Extract the entire GitHub ZIP before starting the editor.
    goto failure
)

set "editor_compiler=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%editor_compiler%" set "editor_compiler=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%editor_compiler%" (
    echo 找不到 .NET Framework 4.x 的 C# 編譯器。
    echo Could not find the .NET Framework 4.x C# compiler.
    goto failure
)

echo 正在建置柏德之門與冰風之谷修改器...
echo Building the Baldur's Gate and Icewind Dale editor...
"%editor_compiler%" /nologo /target:winexe /platform:anycpu /codepage:65001 /optimize+ /warn:4 /out:"%editor_exe%" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.Linq.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "%editor_root%src\*.cs"
if errorlevel 1 goto failure
if not exist "%editor_exe%" goto failure
if /i "%editor_mode%"=="--build-only" goto success

:launch
start "" /d "%editor_root%." "%editor_exe%"
if errorlevel 1 goto failure

:success
if defined editor_codepage chcp %editor_codepage% >nul
exit /b 0

:failure
echo 無法開啟或建置修改器。請參考上方訊息。
echo Could not start or build the editor. See the messages above.
if defined editor_codepage chcp %editor_codepage% >nul
if /i "%editor_mode%"=="--build-only" exit /b 1
pause
exit /b 1
