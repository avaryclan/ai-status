@echo off
rem Redraws the Windows pictures in docs\images.
setlocal
cd /d "%~dp0.."
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
if not exist dist mkdir dist
"%FW%\csc.exe" /nologo /target:exe /platform:x64 /codepage:65001 /main:AiStatus.Screenshots /out:dist\Screenshots.exe ^
  /win32manifest:src\app.manifest /resource:src\app.ico,icon /lib:"%FW%\WPF" ^
  /r:PresentationCore.dll /r:PresentationFramework.dll /r:WindowsBase.dll /r:"%FW%\System.Xaml.dll" ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll ^
  tools\Screenshots.cs src\app\*.cs src\setup\*.cs src\shared\*.cs || exit /b 1
dist\Screenshots.exe docs\images
set RESULT=%ERRORLEVEL%
del dist\Screenshots.exe
exit /b %RESULT%
