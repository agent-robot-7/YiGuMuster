param(
    [string]$Workspace=(Split-Path (Split-Path $PSScriptRoot)),
    [string]$Game=([IO.Path]::Combine([Environment]::GetFolderPath("ProgramFilesX86"), "Steam\steamapps\common\Mount & Blade II Bannerlord")),
    [string]$Harmony=([IO.Path]::GetFullPath((Join-Path $Game "..\..\workshop\content\261550\2859188632\bin\Win64_Shipping_Client"))),
    [string]$OldDll,
    [string]$NewDll
)
$ErrorActionPreference='Stop'
$bin='Modules\YiGuMuster\bin\Win64_Shipping_Client\YiGuMuster.dll'
if(!$OldDll){$OldDll=Join-Path $Workspace "YiGuMuster-2.8.1\$bin"}
if(!$NewDll){$NewDll=Join-Path (Split-Path $PSScriptRoot) $bin}
$run=Join-Path $PSScriptRoot ('cross-'+[guid]::NewGuid().ToString('N').Substring(0,8))
[void][IO.Directory]::CreateDirectory($run)
foreach($folder in 'old','new'){
    $src=if($folder -eq 'old'){$OldDll}else{$NewDll}
    [void][IO.Directory]::CreateDirectory("$run\$folder")
    $file=Join-Path $run "$folder\YiGuMuster.dll"
    Copy-Item -LiteralPath $src -Destination $file
    $hash=(Get-FileHash -LiteralPath $src).Hash
    if($hash -ne (Get-FileHash -LiteralPath $file).Hash){throw "DLL copy mismatch: $src"}
    Write-Output "$folder $hash"
}
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /utf8output /codepage:65001 /platform:x64 /target:exe "/out:$run\CrossStorage.exe" "/reference:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\netstandard.dll" "/reference:$Game\bin\Win64_Shipping_Client\TaleWorlds.CampaignSystem.dll" "$PSScriptRoot\CrossStorage.cs" "$PSScriptRoot\CommandMigration.cs"
if($LASTEXITCODE){throw 'compile failed'}
foreach($stage in 'old-create','new-upgrade','new-check','old-rewrite','new-after-downgrade'){
    $folder=if($stage.StartsWith('old')){'old'}else{'new'}
    & "$run\CrossStorage.exe" "$run\$folder\YiGuMuster.dll" $stage $run "$Game\bin\Win64_Shipping_Client" "$Game\Modules\Native\bin\Win64_Shipping_Client" $Harmony
    if($LASTEXITCODE){throw "cross version test failed: $stage"}
}
$prior=[Reflection.AssemblyName]::GetAssemblyName($OldDll).Version.ToString()
Write-Output "PASS $prior -> 5.0.0 -> $prior -> 5.0.0. Base archives preserved. Synthetic fixtures in $run"
