param([string]$Root=(Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference="Stop"
$compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$temp=Join-Path ([IO.Path]::GetTempPath()) ("YiGuMuster-Ink-"+[guid]::NewGuid().ToString('N')+".exe")
try {
    & $compiler /nologo /utf8output /optimize+ /codepage:65001 /target:exe /reference:System.Drawing.dll /reference:System.Xml.Linq.dll "/out:$temp" "$PSScriptRoot\Ink.cs" "$PSScriptRoot\AtlasBase43.cs"
    if($LASTEXITCODE -ne 0){throw 'Art compiler failed'}
    & $temp "$Root\Modules\YiGuMuster"
    if($LASTEXITCODE -ne 0){throw 'Atlas generation failed'}
}finally{
    if(Test-Path -LiteralPath $temp){[IO.File]::Delete($temp)}
}
