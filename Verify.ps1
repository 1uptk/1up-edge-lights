param([string]$Original)
$ErrorActionPreference='Stop'
if($Original){
 if((Get-FileHash -LiteralPath $Original).Hash -ne '35A1473E701906BFEFD5CF721337AD5993C4B5254F99B720F4267E359A127065'){throw 'Original EXE hash mismatch'}
 Write-Output 'Original EXE matches exact release hash.'
}
$path=Join-Path $PSScriptRoot 'rebuilt\1upEdgeLights.exe'
$bytes=[IO.File]::ReadAllBytes($path)
if($bytes.Length -ne 50176 -or [BitConverter]::ToInt32($bytes,60) -ne 128){throw 'Different PE layout. Review compiler version and inputs.'}
# Fixed offsets for this specific build only. No file is modified or executed.
[Array]::Clear($bytes,136,4)
[Array]::Clear($bytes,42420,16)
$hash=[BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($bytes)).Replace('-','')
if($hash -ne '3BD03F256AFF23EEFA9B69D123756B0DE6EA787D2EC704E98890DE480D19C7AD'){throw 'Normalized rebuild differs from the release. Review the toolchain and source.'}
Write-Output 'Rebuild matches the release outside the PE timestamp and module ID.'
