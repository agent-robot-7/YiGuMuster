param(
    [string]$Game = ([IO.Path]::Combine([Environment]::GetFolderPath("ProgramFilesX86"), "Steam\steamapps\common\Mount & Blade II Bannerlord")),
    [string]$HarmonyFolder = ([IO.Path]::GetFullPath((Join-Path $Game "..\..\workshop\content\261550\2859188632"))),
    [string]$Module = (Join-Path $PSScriptRoot 'Modules\YiGuMuster')
)
$ErrorActionPreference = 'Stop'
$bin = Join-Path $Game 'bin\Win64_Shipping_Client'
foreach ($lib in 'Library', 'ModuleManager', 'Core.ViewModelCollection', 'CampaignSystem.ViewModelCollection', 'MountAndBlade.ViewModelCollection') {
    [void][Reflection.Assembly]::LoadFrom("$bin\TaleWorlds.$lib.dll")
}
$info = [TaleWorlds.ModuleManager.ModuleInfo]::new()
$info.LoadWithFullPath($Module)
if ($info.Id -ne 'YiGuMuster' -or $info.Category.ToString() -ne 'Singleplayer' -or
    $info.Type.ToString() -ne 'Community' -or $info.SubModules.Count -ne 1) {
    throw 'Unexpected module metadata'
}
foreach ($dependency in $info.DependedModules) {
    $dep = [TaleWorlds.ModuleManager.ModuleInfo]::new()
    $folder=Join-Path "$Game\Modules" $dependency.ModuleId
    if ($dependency.ModuleId -eq 'Bannerlord.Harmony') { $folder = $HarmonyFolder }
    $dep.LoadWithFullPath($folder)
    $expected = $dependency.Version.ToString().Split('.')[0..2] -join '.'
    $actual = $dep.Version.ToString().Split('.')[0..2] -join '.'
    if ($dep.Id -ne $dependency.ModuleId -or $actual -ne $expected) {
        throw "Unexpected dependency $($dep.Id) $($dep.Version). Expected $($dependency.ModuleId) $expected"
    }
    Write-Output ("Dependency {0} {1}" -f $dep.Id, $dep.Version)
}
$sub = $info.SubModules[0]
if ($sub.DLLName -ne 'YiGuMuster.dll' -or $sub.SubModuleClassTypeName -ne 'YiGuMuster.SubModule') {
    throw 'Unexpected entry point'
}
$file = Join-Path $Module "bin\Win64_Shipping_Client\$($sub.DLLName)"
$mod = [Reflection.Assembly]::LoadFrom($file)
foreach ($ref in $mod.GetReferencedAssemblies()) {
    if ($ref.Name -eq '0Harmony') { [void][Reflection.Assembly]::LoadFrom("$HarmonyFolder\bin\Win64_Shipping_Client\0Harmony.dll") }
    if ($ref.Name -eq 'TaleWorlds.MountAndBlade.View') {
        [void][Reflection.Assembly]::LoadFrom("$Game\Modules\Native\bin\Win64_Shipping_Client\TaleWorlds.MountAndBlade.View.dll")
    }
    elseif ($ref.Name.StartsWith('TaleWorlds.')) {
        [void][Reflection.Assembly]::LoadFrom((Join-Path $bin ($ref.Name + '.dll')))
    }
}
$entry = $mod.GetType($sub.SubModuleClassTypeName, $true)
if ($entry.BaseType.FullName -ne 'TaleWorlds.MountAndBlade.MBSubModuleBase' -or
    $mod.GetName().Version.ToString() -ne $info.Version.ToString().TrimStart('v')) { throw 'Entry point or version mismatch' }
[void][System.Activator]::CreateInstance($entry)
$flags = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic,DeclaredOnly'
$prepared = 0
foreach ($t in $mod.GetTypes()) {
    foreach ($m in @($t.GetMethods($flags)) + @($t.GetConstructors($flags))) {
        if (-not $m.ContainsGenericParameters -and $m.GetMethodBody()) {
            [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($m.MethodHandle)
            $prepared++
        }
    }
}
Write-Output ("PASS: {0} {1} ({2} compiled methods), {3}" -f $info.Name, $info.Version, $prepared, $file)

if ('YiGuMuster.Report.html' -notin $mod.GetManifestResourceNames()) { throw 'Missing HTML' }
$template=Join-Path $PSScriptRoot 'ui\Report.html'
if(Test-Path -LiteralPath $template){
    $embedded=$mod.GetManifestResourceStream('YiGuMuster.Report.html')
    try{
        if((Get-FileHash -InputStream $embedded).Hash -ne (Get-FileHash -LiteralPath $template).Hash){throw 'Outdated embedded report template'}
    }finally{$embedded.Dispose()}
    Write-Output 'PASS embedded report template identical to ui/Report.html'
}
& "$PSScriptRoot\VerifyGui.ps1" -Game $Game -Module $Module -Assembly $mod
