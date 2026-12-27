@echo off
setlocal
cd /d "%~dp0"
set "FX=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "WPF=%FX%\WPF"
if not exist "%FX%\csc.exe" (
    echo Windows x64 with .NET Framework 4.8 is required.
    exit /b 1
)
if not exist dist mkdir dist
if not exist dist exit /b 1
set "flags=/nologo /optimize+ /platform:x64 /codepage:65001 /win32icon:src\Pawtime.ico /r:System.Xaml.dll,System.Drawing.dll,System.Windows.Forms.dll /resource:src\Panel.xaml,Panel.xaml"
set "refs=%WPF%\PresentationFramework.dll,%WPF%\PresentationCore.dll,%WPF%\WindowsBase.dll,%WPF%\UIAutomationClient.dll,%WPF%\UIAutomationTypes.dll"
(for %%i in (src\art\*.png) do @echo /resource:%%i,%%~nxi)>dist\art.rsp
"%FX%\csc.exe" %flags% "/reference:%refs%" @dist\art.rsp /target:winexe /out:dist\Pawtime.exe src\*.cs
if errorlevel 1 exit /b 1
echo Built dist\Pawtime.exe
if /i not "%~1"=="test" exit /b 0
"%FX%\csc.exe" %flags% "/reference:%refs%" @dist\art.rsp /target:exe /out:dist\Checks.exe /main:Checks src\*.cs tests\*.cs
if errorlevel 1 exit /b 1
dist\Checks.exe %2
exit /b %errorlevel%
