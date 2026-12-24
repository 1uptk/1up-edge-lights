$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
$c="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory -Force rebuilt | Out-Null
& $c /nologo /optimize+ /target:winexe /win32icon:assets\1up.ico /out:rebuilt\1upEdgeLights.exe .\src\1upEdgeLights.cs
if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
Get-FileHash .\rebuilt\1upEdgeLights.exe
} finally { Pop-Location }

