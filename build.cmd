@echo off
rem Builds the program and its installer with the C# compiler that ships with Windows. No SDK needed.
setlocal
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set OPTS=/nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /warnaserror+ ^
  /win32manifest:src\app.manifest /win32icon:src\app.ico /lib:"%FW%\WPF" ^
  /r:PresentationCore.dll /r:PresentationFramework.dll /r:WindowsBase.dll /r:"%FW%\System.Xaml.dll" ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll
if not exist dist mkdir dist
"%FW%\csc.exe" %OPTS% /out:dist\AIStatus.exe /resource:src\app.ico,icon src\app\*.cs src\shared\*.cs || exit /b 1
"%FW%\csc.exe" %OPTS% /out:dist\AIStatusSetup.exe /resource:dist\AIStatus.exe,app /resource:LICENSE.txt,license src\setup\*.cs src\shared\*.cs || exit /b 1
echo Built: %CD%\dist\AIStatus.exe
echo Built: %CD%\dist\AIStatusSetup.exe
