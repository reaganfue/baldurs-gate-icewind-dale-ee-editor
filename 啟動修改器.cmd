@echo off
setlocal EnableExtensions DisableDelayedExpansion

set "editor_codepage="
for /f "tokens=2 delims=:" %%C in ('chcp') do for /f %%D in ("%%C") do set "editor_codepage=%%D"
chcp 65001 >nul

set "editor_root=%~dp0"
set "editor_exe=%editor_root%柏德之門與冰風之谷修改器.exe"
set "editor_mode=%~1"

if /i "%editor_mode%"=="--build-only" goto build
if exist "%editor_exe%" goto launch

:build
if not exist "%editor_root%src\Program.cs" (
    echo 找不到修改器原始碼。請先完整解壓 GitHub 下載的 ZIP。
    goto failure
)

set "editor_compiler=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%editor_compiler%" set "editor_compiler=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%editor_compiler%" (
    echo 找不到 .NET Framework 4.x 的 C# 編譯器。
    goto failure
)

echo 正在建置柏德之門與冰風之谷修改器...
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
if defined editor_codepage chcp %editor_codepage% >nul
if /i "%editor_mode%"=="--build-only" exit /b 1
pause
exit /b 1
