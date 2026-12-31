# Prerequisites: Windows 11 x64, Inno Setup 6, Windows PowerShell.
param([string]$Compiler="ISCC.exe")
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$work=Join-Path $env:TEMP ("LinguaLayer-build-"+[guid]::NewGuid())
$payload=Join-Path $work "payload"
New-Item -ItemType Directory -Path $payload -Force | Out-Null
function Get-CheckedDownload($url,$destination,$sha){
    & curl.exe -fsSL --retry 2 $url -o $destination
    if($LASTEXITCODE -ne 0 -or (Get-FileHash $destination).Hash -ne $sha){throw "Check download: $url"}
}
Get-CheckedDownload 'https://www.python.org/ftp/python/3.14.6/python-3.14.6-embed-amd64.zip' "$work\python.zip" 'DF901E84A896FF1EE720AD03377E0C8D8C2244FDA79808AEEAFF6316DF1CB75C'
Get-CheckedDownload 'https://raw.githubusercontent.com/jrsoftware/issrc/ae8e0815217fb26c6fdfca36273c8be57a804978/Files/Languages/ChineseSimplified.isl' "$work\ChineseSimplified.isl" 'E0B0B350E2245F3C5E65586DFE43D574F6E7F06F2261149ABA284954B3FC9A8D'
Expand-Archive "$work\python.zip" "$payload\runtime\Scripts"
@("python314.zip",".","Lib\site-packages")|Set-Content "$payload\runtime\Scripts\python314._pth" -Encoding ascii
Copy-Item Installer.iss,LinguaLayer.ico $work
Copy-Item LICENSE,README.md,locales.txt,models.txt,starter.txt,words.txt,wheels.txt,translate.py,setup_offline.py,reading.html $payload
& .\build.ps1 -OutputFile "$payload\LinguaLayer.exe"
& $Compiler "$work\Installer.iss"
if($LASTEXITCODE -ne 0){throw "Installer compilation failed"}
Write-Output "$work\dist"

