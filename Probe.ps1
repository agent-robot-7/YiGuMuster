param([string]$Game = ([IO.Path]::Combine([Environment]::GetFolderPath("ProgramFilesX86"), "Steam\steamapps\common\Mount & Blade II Bannerlord")),
      [string]$HarmonyFolder = ([IO.Path]::GetFullPath((Join-Path $Game "..\..\workshop\content\261550\2859188632"))),
      [string]$Module="$PSScriptRoot\Modules\YiGuMuster")
$Root=$PSScriptRoot
$ErrorActionPreference='Stop'
$bin = Join-Path $Game 'bin\Win64_Shipping_Client'
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$out = Join-Path $Root 'tests\MovieProbe.exe'
$options = @('/nologo','/utf8output','/codepage:65001','/optimize+','/target:exe','/platform:x64','/warn:4',
    "/out:$out", "/reference:$(Split-Path $compiler)\netstandard.dll","/reference:$(Split-Path $compiler)\System.ValueTuple.dll","/resource:$Root\ui\Report.html,YiGuMuster.Report.html")
foreach ($name in 'MountAndBlade','Core','Library','Localization','DotNet','Engine','ObjectSystem','SaveSystem','CampaignSystem','NavigationSystem','InputSystem') { $options += "/reference:$bin\TaleWorlds.$name.dll" }
$options += Get-ChildItem -LiteralPath "$Root\src" -Filter '*.cs' -File | ForEach-Object FullName
$options += "/reference:$HarmonyFolder\bin\Win64_Shipping_Client\0Harmony.dll"
$options += "/reference:$Game\Modules\Native\bin\Win64_Shipping_Client\TaleWorlds.MountAndBlade.View.dll"
foreach ($name in 'Engine.GauntletUI','GauntletUI','GauntletUI.Data','GauntletUI.PrefabSystem','ScreenSystem','TwoDimension') { $options += "/reference:$bin\TaleWorlds.$name.dll" }
$options += "/reference:$bin\System.Numerics.Vectors.dll"
$options += "/reference:$bin\TaleWorlds.MountAndBlade.ViewModelCollection.dll"
$options += "/reference:$bin\TaleWorlds.CampaignSystem.ViewModelCollection.dll"
$options += "/reference:System.Web.Extensions.dll"
$options += "$Root\ui\MovieProbe.cs"
& $compiler @options
if($LASTEXITCODE -ne 0){throw "Probe compilation failed"}
foreach($size in @(@(1920,1080),@(1280,720),@(1366,768),@(2560,1080),@(3840,2160),@(1024,768))){
    & $out $Game $Module "$HarmonyFolder\bin\Win64_Shipping_Client" $size[0] $size[1]
    if($LASTEXITCODE -ne 0){throw "Movie probe failed at $size"}
}
