param([string]$Maps)
$ErrorActionPreference='Stop'
$inputFile=if($Maps){(Resolve-Path -LiteralPath $Maps).Path}
Push-Location $PSScriptRoot
try {
$c="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory -Force rebuilt,rebuilt\work,rebuilt\outputs | Out-Null
if($inputFile){
 if((Get-FileHash -LiteralPath $inputFile).Hash -ne '9AB069155AE7343F9402D532167C2B8BB145460344FB2E8C4A60819D48DAA3F4'){throw 'Unexpected replay input'}
 Copy-Item -LiteralPath $inputFile -Destination rebuilt\work\maps.raw
 $src='.\tests\playtest.cs'
}else{
 # Run just the synthetic checks without the private footage.
 $code=Get-Content -Raw tests\playtest.cs
 $start=$code.IndexOf(' var edge=new Edge();edge.Size=new Size(1146,720);')
 $end=$code.IndexOf(' public void Relearn()', $start)
 if($start -lt 0 -or $end -le $start){throw 'Unexpected test source layout'}
 ($code.Substring(0,$start)+' } '+$code.Substring($end)) | Set-Content rebuilt\synthetic.cs
 $src='.\rebuilt\synthetic.cs'
}
& $c /nologo /optimize+ /out:rebuilt\playtest.exe $src
if($LASTEXITCODE -ne 0){throw 'Test compilation failed'}
Set-Location rebuilt
& .\playtest.exe
if($LASTEXITCODE -ne 0){throw 'Test run failed'}
} finally { Pop-Location }

