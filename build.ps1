param([string]$OutputFile="LinguaLayer.exe")
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$f\csc.exe" /nologo /target:winexe /win32icon:LinguaLayer.ico /optimize+ /codepage:65001 /lib:"$f\WPF" /r:UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll /out:$OutputFile Main.cs SettingsResources.cs Offline.cs Languages.cs
if ($LASTEXITCODE) {throw 'Build failed'}

