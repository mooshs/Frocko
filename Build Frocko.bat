@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "NET=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "TEMP=%CD%\runtime\temp"
set "TMP=%TEMP%"
if not exist "%TEMP%\" mkdir "%TEMP%" || exit /b 1
"%NET%\csc.exe" /nologo /target:winexe /platform:x64 /win32icon:frog.ico /out:Frocko.exe /lib:"%NET%\WPF" /r:UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll,PresentationCore.dll,System.Windows.Forms.dll,System.Drawing.dll,System.Web.Extensions.dll,System.Security.dll /resource:Frocko.public.xml,FrockoKey Identity.cs Power.cs Updates.cs Recovery.cs Distribution.cs Scientist.cs Frocko.cs Appearance.cs Customize.cs SoundPack.cs Privacy.cs
exit /b %errorlevel%
