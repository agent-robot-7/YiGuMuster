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
$sprites+=[IO.File]::ReadAllText("$Module\GUI\YiGuMusterFolioSpriteData.xml")
[xml]$brushDoc=Get-Content "$Module\GUI\Brushes\YiGuMusterFolio.xml" -Raw
foreach($br in $brushDoc.Brushes.Brush){
    if($brushes.ContainsKey($br.Name)){throw "Brush collision $($br.Name)"}
    $brushes[$br.Name]=$true
    foreach($brLayer in $br.Layers.BrushLayer){
        if(!$sprites.Contains("<Name>$($brLayer.Sprite)</Name>")){throw "Missing brush sprite $($brLayer.Sprite)"}
    }
}
$vm=$Assembly.GetType("YiGuMuster.RosterVM",$true)
$figure=$Assembly.GetType("YiGuMuster.ArmoryFigure41",$true)
$row=$Assembly.GetType("YiGuMuster.RosterChoiceVM",$true)
$card=$Assembly.GetType("YiGuMuster.SoldierCardVM",$true)
$historySamples=Get-Content -Raw (Join-Path $PSScriptRoot 'preview.json') | ConvertFrom-Json -AsHashtable
$historyStates=@($historySamples['history-tags'].Card,$historySamples['history-expanded'].Card)
foreach($i in 0,1){
    $history=$historyStates[$i]
    $rows=@(5,8)[$i]
    if($history.HistoryRows.Count -ne $rows -or $history.HistoryListHeight -ne $rows*60 -or
       $history.HistoryHeight -ne $history.HistoryListHeight+48 -or $history.HistoryTop+$history.HistoryHeight -ne 785){
        throw "Unexpected service history geometry ($rows rows)"
    }
}
$bound=0
foreach($e in $all){
    $kind=$e.LocalName
    $type=$types[$kind]
    if(!$type){throw "No widget $kind"}
    $source=if($e.SelectSingleNode('ancestor::ItemTemplate')){$row}elseif($e.SelectSingleNode("ancestor::*[@DataSource='{ArmorFigure}']")){$figure}elseif($e.SelectSingleNode("ancestor::*[@DataSource='{Card}' or @DataSource='{PickCard}']")){$card}else{$vm}
    foreach($attr in $e.Attributes){
        $key=$attr.LocalName; $v=$attr.Value
        if($key -eq 'DataSource'){
            if(!$source.GetProperty($v.Trim('{}'))){throw "Unknown source $v"}
            $bound++
            continue
        }
        if($key -in 'Command.Click','Command.HoverBegin','Command.HoverEnd'){
            $handler=if($kind -eq 'HintWidget'){$Assembly.GetType('YiGuMuster.RosterHint42',$true)}else{$source}
            if(!$handler.GetMethod($v)){throw "No command $v on $handler"}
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
    # The layered atlas shares one canvas. Runtime projection and clipped map
    # bounds are checked in the route and native input scenarios.
    if($e.SelectSingleNode("ancestor::*[@Id='World43']")){continue}
    # A trend line extends into the next column. Measure it in plot coordinates below.
    if(($e.PositionXOffset -like '@*' -or $e.PositionYOffset -like '@*' -or $e.Rotation -like '@*') -and
       $e.SelectSingleNode("ancestor::ItemTemplate/parent::*[@DataSource='{Points}']")){continue}
    $maxWidth=if($e.SuggestedWidth -eq '@ProficiencyWidth43'){270}elseif($e.SuggestedWidth -in '@FatalWidth','@InjuryWidth'){200}elseif($e.SuggestedWidth -eq '@ForceWidth'){600}elseif($e.SuggestedWidth -eq '@KillBar'){271}elseif($e.SuggestedWidth -eq '@MeterWidth'){764}else{[double]$e.SuggestedWidth}
    $states=if($e.PositionXOffset -eq '@KitX'){@{KitX=0;KitY=0},@{KitX=1704;KitY=934}}
        elseif('@EditHeight' -in $e.SuggestedHeight,$parent.SuggestedHeight){@{EditHeight=68},@{EditHeight=132}}
        elseif($e.SuggestedHeight -like '@History*' -or $parent.SuggestedHeight -like '@History*'){$historyStates}
        else{@{}}
    foreach($state in $states){
        $height=if($e.SuggestedHeight -like '@*'){$state[$e.SuggestedHeight.Substring(1)]}else{[double]$e.SuggestedHeight}
        $limit=if($parent.SuggestedHeight -like '@*'){$state[$parent.SuggestedHeight.Substring(1)]}else{[double]$parent.SuggestedHeight}
        $top=if($e.PositionYOffset -like '@*'){$state[$e.PositionYOffset.Substring(1)]}else{[double]$e.PositionYOffset}
        if($null -in $height,$limit,$top){throw "Missing layout binding $($e.OuterXml.Substring(0,125))"}
        $left=if($e.PositionXOffset -eq '@KitX'){$state.KitX}else{[double]$e.PositionXOffset}
        if($left+$maxWidth -gt [double]$parent.SuggestedWidth -or
           $top -lt 0 -or $top+$height -gt $limit){throw "Overflow $($e.OuterXml.Substring(0,125))"}
    }
}

function Get-PlotNumber([string]$value,$point){
    if($value.StartsWith('@')){
        $name=$value.Substring(1)
        if($null -eq $point[$name]){throw "Missing plot value $value"}
        $value=$point[$name]
    }
    $n=[double]$value
    if(![double]::IsFinite($n)){throw "Invalid plot value $value"}
    return $n
}
function Test-TrendGeometry($plot,$points){
    $cell=$plot.SelectSingleNode('ItemTemplate/*[1]')
    $cellWidth=[double]$cell.SuggestedWidth
    $step=$cellWidth+(Get-PlotNumber $cell.MarginLeft $points[0])+(Get-PlotNumber $cell.MarginRight $points[0])
    $height=[double]$cell.SuggestedHeight
    if($points.Count*$step -gt [double]$plot.SuggestedWidth){throw 'Too many columns for trend plot'}
    $shapes=$cell.SelectNodes('Children/*')
    for($i=0;$i -lt $points.Count;$i++){
        $point=$points[$i]
        $canLink=$point.Known -and $i+1 -lt $points.Count -and $points[$i+1].Known
        if($point.SecondLink -ne ($point.Paired -and $canLink) -or $point.SecondPoint -ne ($point.Paired -and $point.Known)){throw "Unexpected second series at point $i"}
        if([bool]$point.Linked -ne $canLink){throw "Unexpected link at point $i"}
        foreach($shape in $shapes){
            if($shape.IsVisible -like '@*' -and !$point[$shape.IsVisible.Substring(1)]){continue}
            $x=Get-PlotNumber $shape.PositionXOffset $point
            $y=Get-PlotNumber $shape.PositionYOffset $point
            $w=Get-PlotNumber $shape.SuggestedWidth $point
            $h=Get-PlotNumber $shape.SuggestedHeight $point
            if($shape.SuggestedWidth -notin '@LengthA','@LengthB'){
                if($x -lt 0 -or $y -lt 0 -or $x+$w -gt $cellWidth -or $y+$h -gt $height){throw "Plot overflow at point $i ($($shape.PositionYOffset))"}
                continue
            }
            $s=$shape.SuggestedWidth.Substring('@Length'.Length)
            if($w -lt $step -or $w -gt 816){throw "Invalid line length $w at $i$s"}
            $rad=(Get-PlotNumber $shape.Rotation $point)*[Math]::PI/180
            $dx=[Math]::Cos($rad)*$w
            $dy=[Math]::Sin($rad)*$w
            $marker=$cell.SelectSingleNode("Children/*[@PositionYOffset='@Marker$s']")
            $mx=[double]$marker.PositionXOffset+[double]$marker.SuggestedWidth/2
            $my=(Get-PlotNumber $marker.PositionYOffset $point)+[double]$marker.SuggestedHeight/2
            $nextY=(Get-PlotNumber $marker.PositionYOffset $points[$i+1])+[double]$marker.SuggestedHeight/2
            if([Math]::Abs($x-$mx) -gt 0.1 -or [Math]::Abs($y+$h/2-$my) -gt 0.1 -or
               [Math]::Abs($dx-$step) -gt 0.1 -or [Math]::Abs($my+$dy-$nextY) -gt 0.1){throw "Detached segment at $i$s"}
            # The envelope of the rotated rectangle includes half the stroke normal on each side.
            $padX=[Math]::Abs([Math]::Sin($rad))*$h/2
            $padY=[Math]::Abs([Math]::Cos($rad))*$h/2
            if($x-$padX -lt 0 -or $x+$dx+$padX -gt 2*$step -or
               [Math]::Min($my,$nextY)-$padY -lt 0 -or [Math]::Max($my,$nextY)+$padY -gt $height){throw "Line overflow at $i$s"}
        }
    }
}
$plot=$doc.SelectSingleNode("//*[@DataSource='{Points}']")
if(!$plot){throw 'Missing trend plot'}
$cell=$plot.SelectSingleNode('ItemTemplate/*[1]')
if($plot.'StackLayout.LayoutMethod' -ne 'HorizontalLeftToRight' -or $cell.ClipContents -eq 'true' -or $cell.ClipHorizontalContent -eq 'true'){throw 'Trend columns must allow lines to cross into the next column'}
foreach($s in 'A','B'){
    $linked=if($s -eq 'A'){'@Linked'}else{'@SecondLink'}
    $known=if($s -eq 'A'){'@Known'}else{'@SecondPoint'}
    $line=$cell.SelectSingleNode("Children/*[@SuggestedWidth='@Length$s']")
    $marker=$cell.SelectSingleNode("Children/*[@PositionYOffset='@Marker$s']")
    if(!$line -or $line.Rotation -ne "@Angle$s" -or $line.PositionYOffset -ne "@Top$s" -or
       !$line.HasAttribute('PivotX') -or [double]$line.PivotX -ne 0 -or [double]$line.PivotY -ne 0.5 -or $line.IsVisible -ne $linked -or
       !$marker -or $marker.IsVisible -ne $known){throw "Inconsistent chart bindings for series $s"}
}
$sample=Join-Path $PSScriptRoot 'preview.json'
if(Test-Path -LiteralPath $sample){
    $views=Get-Content -LiteralPath $sample -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
    $checked=0
    foreach($view in $views.Values){
        if($view.Points.Count){
            Test-TrendGeometry $plot $view.Points
            $checked+=$view.Points.Count
        }
    }
    if($checked){Write-Output "PASS trend geometry for $checked points, link continuity and rotated bounds."}
}
$sheet=$doc.SelectSingleNode("//*[@Id='RosterSheet']")
foreach($axis in 'Width','Height'){
    $value=$vm.GetField("Window$axis",[Reflection.BindingFlags]'Static,NonPublic').GetRawConstantValue()
    if($value -ne [int]$sheet.GetAttribute("Suggested$axis")){throw "Wheel mapping mismatch on $axis"}
}
foreach($size in @(@(1280,720),@(1366,768),@(1920,1080),@(2560,1080),@(3840,2160),@(1024,768))){
    $scale=[Math]::Min($size[0]/(1920*0.98),$size[1]/1080)
    if((28+[int]$sheet.SuggestedWidth)*$scale -ge $size[0] -or (28+[int]$sheet.SuggestedHeight)*$scale -ge $size[1]){throw "Overflow at $size"}
}
Write-Output "PASS native prefab, $n widgets, $bound bindings/commands, brush and sprite references, 6 layout sizes."
