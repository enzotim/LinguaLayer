@echo off
cd /d "%~dp0"
if not exist LinguaLayer.exe powershell.exe -NoProfile -Command "$f=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'; & (Join-Path $f csc.exe) /nologo /target:winexe /win32icon:LinguaLayer.ico /optimize+ /codepage:65001 /lib:$f\WPF /r:UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll /out:LinguaLayer.exe Main.cs SettingsResources.cs Offline.cs Languages.cs"
if not exist LinguaLayer.exe (pause & exit /b 1)
start "" "%~dp0LinguaLayer.exe"

