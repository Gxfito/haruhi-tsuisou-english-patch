@echo off
rem Builds dist\HaruhiPatcher.exe with the C# compiler that comes with Windows (.NET Framework 4).
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo csc.exe not found. Install .NET Framework 4.8.
  exit /b 1
)
if not exist "%~dp0dist" mkdir "%~dp0dist"
"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /out:"%~dp0dist\HaruhiPatcher.exe" ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /resource:"%~dp0assets\logo.png",HaruhiPatcher.logo.png ^
  "%~dp0src\Program.cs" "%~dp0src\PatchFormat.cs" "%~dp0src\MainForm.cs"
exit /b %ERRORLEVEL%
