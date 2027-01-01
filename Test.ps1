param([string]$Game = ([IO.Path]::Combine([Environment]::GetFolderPath("ProgramFilesX86"), "Steam\steamapps\common\Mount & Blade II Bannerlord")),
      [string]$HarmonyFolder = ([IO.Path]::GetFullPath((Join-Path $Game "..\..\workshop\content\261550\2859188632"))))
$ErrorActionPreference='Stop'
$bin = Join-Path $Game 'bin\Win64_Shipping_Client'
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$out = Join-Path $PSScriptRoot 'tests\Scenarios.exe'
$options = @('/nologo','/utf8output','/codepage:65001','/optimize+','/target:exe','/platform:x64','/warn:4',
    "/out:$out", "/reference:$(Split-Path $compiler)\netstandard.dll","/reference:$(Split-Path $compiler)\System.ValueTuple.dll","/resource:$PSScriptRoot\ui\Report.html,YiGuMuster.Report.html")
foreach ($name in 'MountAndBlade','Core','Library','Localization','DotNet','Engine','ObjectSystem','SaveSystem','CampaignSystem','NavigationSystem','InputSystem') { $options += "/reference:$bin\TaleWorlds.$name.dll" }
$options += Get-ChildItem -LiteralPath "$PSScriptRoot\src" -Filter '*.cs' -File | ForEach-Object FullName
$options += "/reference:$HarmonyFolder\bin\Win64_Shipping_Client\0Harmony.dll"
$options += "/reference:$Game\Modules\Native\bin\Win64_Shipping_Client\TaleWorlds.MountAndBlade.View.dll"
foreach ($name in 'Engine.GauntletUI','GauntletUI','GauntletUI.Data','GauntletUI.PrefabSystem','ScreenSystem','TwoDimension') { $options += "/reference:$bin\TaleWorlds.$name.dll" }
$options += "/reference:$bin\System.Numerics.Vectors.dll"
$options += "/reference:$bin\TaleWorlds.MountAndBlade.ViewModelCollection.dll"
$options += "/reference:$bin\TaleWorlds.CampaignSystem.ViewModelCollection.dll"
$options += "/reference:System.Web.Extensions.dll"
$options += Get-ChildItem -LiteralPath "$PSScriptRoot\tests" -Filter '*.cs' -File | ForEach-Object FullName
& $compiler @options
if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed' }
& $out $bin "$Game\Modules\YiGuThreeKingdoms\ModuleData" "$PSScriptRoot\sample.html" "$HarmonyFolder\bin\Win64_Shipping_Client"
if ($LASTEXITCODE -ne 0) { throw 'Scenario failed' }
# The patrol fixture sets transient native game globals. Keep it in its own process.
& $out $bin "$Game\Modules\YiGuThreeKingdoms\ModuleData" "$PSScriptRoot\sample.html" "$HarmonyFolder\bin\Win64_Shipping_Client" field-scan
if ($LASTEXITCODE -ne 0) { throw 'Patrol scenario failed' }
& $out $bin "$Game\Modules\YiGuThreeKingdoms\ModuleData" "$PSScriptRoot\sample.html" "$HarmonyFolder\bin\Win64_Shipping_Client" field-retreat
if ($LASTEXITCODE -ne 0) { throw 'Withdrawal scenario failed' }
