param([string]$Game,[string]$Module,[Reflection.Assembly]$Assembly)
$ErrorActionPreference='Stop'
$bin=Join-Path $Game 'bin\Win64_Shipping_Client'
$file=Join-Path $Module 'GUI\Prefabs\YiGuMusterRoster.xml'
$types=@{}
foreach($name in 'Library','InputSystem','TwoDimension','GauntletUI','GauntletUI.PrefabSystem','GauntletUI.Data','GauntletUI.ExtraWidgets','MountAndBlade.GauntletUI.Widgets') {
    $lib=[Reflection.Assembly]::LoadFrom("$bin\TaleWorlds.$name.dll")
    try { $entries=$lib.GetTypes() }catch [Reflection.ReflectionTypeLoadException] { $entries=$_.Exception.Types }
    foreach($type in $entries) {if($type) {$types[$type.Name]=$type}}
}
$ctx=[TaleWorlds.GauntletUI.PrefabSystem.PrefabExtensionContext]::new()
$attrs=[TaleWorlds.GauntletUI.PrefabSystem.WidgetAttributeContext]::new()
$binding=[TaleWorlds.GauntletUI.Data.PrefabDatabindingExtension]::new()
$ctx.AddExtension($binding)
$binding.GetType().GetMethod('RegisterAttributeTypes',[Reflection.BindingFlags]'NonPublic,Instance').Invoke($binding,@($attrs))
$prefab=[TaleWorlds.GauntletUI.PrefabSystem.WidgetPrefab]::LoadFrom($ctx,$attrs,$file)
if(!$prefab.RootTemplate){throw 'Prefab was not parsed.'}
function Measure-WidgetTree($node) {
    $count=1
    for($i=0;$i -lt $node.ChildCount;$i++) { $count+=Measure-WidgetTree $node.GetChildAt($i) }
    $tpl=$node.GetExtensionData[TaleWorlds.GauntletUI.Data.ItemTemplateUsage]()
    if($tpl){$count+=Measure-WidgetTree $tpl.DefaultItemTemplate}
    return $count
}
$n=Measure-WidgetTree $prefab.RootTemplate
[xml]$doc=Get-Content -LiteralPath $file -Raw -Encoding utf8
$all=$doc.SelectNodes('//*[@WidthSizePolicy] | //NavigationScopeTargeter')
if($n -ne $all.Count){throw "Widget mismatch $n vs $($all.Count)"}
$brushes=@{}
foreach($folder in 'Native','SandBox','YiGuThreeKingdoms'){
    foreach($path in Get-ChildItem -LiteralPath "$Game\Modules\$folder\GUI\Brushes" -File -Filter '*.xml'){
        $raw=[IO.File]::ReadAllText($path.FullName)
        foreach($match in [regex]::Matches($raw,'<Brush\s+Name="([^"]+)"')){$brushes[$match.Groups[1].Value]=$true}
    }
}
$sprites=[IO.File]::ReadAllText("$Game\Modules\Native\GUI\NativeSpriteData.xml")
$vm=$Assembly.GetType("YiGuMuster.RosterVM",$true)
$row=$Assembly.GetType("YiGuMuster.RosterChoiceVM",$true)
$card=$Assembly.GetType("YiGuMuster.SoldierCardVM",$true)
$bound=0
foreach($e in $all){
    $kind=$e.LocalName
    $type=$types[$kind]
    if(!$type){throw "No widget $kind"}
    $source=if($e.SelectSingleNode('ancestor::ItemTemplate')){$row}elseif($e.SelectSingleNode("ancestor::*[@DataSource='{Card}']")){$card}else{$vm}
    foreach($attr in $e.Attributes){
        $key=$attr.LocalName; $v=$attr.Value
        if($key -eq 'DataSource'){
            if(!$source.GetProperty($v.Trim('{}'))){throw "Unknown source $v"}
            $bound++
            continue
        }
        if($key -eq 'Command.Click'){
            if(!$source.GetMethod($v)){throw "No command $v on $source"}
            $bound++
            continue
        }
        if($key -eq 'Brush' -and !$brushes.ContainsKey($v)){throw "Missing brush $v"}
        if($key -eq 'Sprite' -and !$sprites.Contains("<Name>$v</Name>")){throw "Missing sprite $v"}
        if($key -eq 'StackLayout.LayoutMethod'){continue}
        $property=if($key.StartsWith('Brush.')){$types['Brush'].GetProperty($key.Substring(6))}else{$type.GetProperty($key)}
        if(!$property){ throw "Unknown attribute $kind.$key" }
        if($v.StartsWith('@')){
            $b=$source.GetProperty($v.Substring(1))
            if(!$b -or $b.PropertyType -ne $property.PropertyType){throw "Invalid binding $source.$v to $kind.$key"}
            $bound++
        }elseif($property.PropertyType.IsEnum){[void][Enum]::Parse($property.PropertyType,$v)}
    }
    if($kind -eq 'NavigationScopeTargeter' -or !$e.HasAttribute('PositionXOffset')) {continue}
    $parent=$e.SelectSingleNode('ancestor::*[@SuggestedWidth][1]')
    if($null -eq $parent){continue}
    if([int]$e.PositionXOffset+[int]$e.SuggestedWidth -gt [int]$parent.SuggestedWidth -or
       [int]$e.PositionYOffset+[int]$e.SuggestedHeight -gt [int]$parent.SuggestedHeight){throw "Overflow $($e.OuterXml.Substring(0,125))"}
}
$sheet=$doc.SelectSingleNode("//*[@Id='RosterSheet']")
foreach($size in @(@(1280,720),@(1366,768),@(1920,1080),@(2560,1080),@(3840,2160),@(1024,768))){
    $scale=[Math]::Min($size[0]/(1920*0.98),$size[1]/1080)
    if((28+[int]$sheet.SuggestedWidth)*$scale -ge $size[0] -or (28+[int]$sheet.SuggestedHeight)*$scale -ge $size[1]){throw "Overflow at $size"}
}
Write-Output "PASS native prefab, $n widgets, $bound bindings/commands, brush and sprite references, 6 layout sizes."
