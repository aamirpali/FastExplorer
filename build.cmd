@echo off
setlocal
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "CSC=%FW%\csc.exe"
if not exist "%CSC%" (
  echo csc.exe not found at "%CSC%"
  exit /b 1
)
if not exist "%~dp0build" mkdir "%~dp0build"

rem csc.exe fails to write its Win32 resource when the output path contains spaces
rem (error CS1567), so compile into a space-free staging folder and copy the result.
set "STAGE=%TEMP%\FastExplorerBuild"
if not exist "%STAGE%" mkdir "%STAGE%"

"%CSC%" /nologo /noconfig /target:winexe /platform:x64 /optimize+ /debug- /warn:4 ^
  /lib:"%FW%" ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /win32manifest:"%~dp0app.manifest" ^
  /out:"%STAGE%\FastExplorer.exe" ^
  "%~dp0src\*.cs"
if errorlevel 1 exit /b 1

copy /y "%STAGE%\FastExplorer.exe" "%~dp0build\FastExplorer.exe" >nul
if errorlevel 1 exit /b 1
copy /y "%~dp0App.config" "%~dp0build\FastExplorer.exe.config" >nul
if errorlevel 1 exit /b 1
echo Built "%~dp0build\FastExplorer.exe"
