@echo off
cd /d "%~dp0"
set "NET=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "MD=%WINDIR%\System32\WinMetadata"
"%NET%\csc.exe" /nologo /target:winexe /out:AirPodsUtilityApp.exe ^
 /r:"%NET%\System.Runtime.dll" /r:"%NET%\System.Runtime.InteropServices.WindowsRuntime.dll" ^
 /r:"%MD%\Windows.Devices.winmd" /r:"%MD%\Windows.Foundation.winmd" /r:"%MD%\Windows.Storage.winmd" /r:"%MD%\Windows.Networking.winmd" ^
 airpods-utility-windows-app.cs
if errorlevel 1 (echo. & echo BUILD FAILED - open an issue and include the messages above.) else (echo. & echo Built AirPodsUtilityApp.exe)
pause
