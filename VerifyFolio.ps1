# Native Gauntlet resource and typesetting checks. No renderer, save or running game needed.
param([string]$Game=([IO.Path]::Combine([Environment]::GetFolderPath("ProgramFilesX86"), "Steam\steamapps\common\Mount & Blade II Bannerlord")),
      [string]$Module=(Join-Path $PSScriptRoot 'Modules\YiGuMuster'),
      [string]$Sample=(Join-Path $PSScriptRoot 'preview.json'),[switch]$Inspect)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
foreach($name in 'Library','InputSystem','TwoDimension','GauntletUI') {
    [void][Reflection.Assembly]::LoadFrom("$Game\bin\Win64_Shipping_Client\TaleWorlds.$name.dll")
}
$depot=[TaleWorlds.Library.ResourceDepot]::new()
$depot.AddLocation("$Game\","GUI\GauntletUI\")
foreach($folder in @("$Game\Modules\Native","$Game\Modules\SandBox","$Game\Modules\YiGuThreeKingdoms",$Module)) {
    $depot.AddLocation($folder.TrimEnd('\')+'\','GUI\')
}
$depot.CollectResources()
$sprites28=[TaleWorlds.TwoDimension.SpriteData]::new('SpriteData')
$sprites28.Load($depot)
$fonts28=[TaleWorlds.GauntletUI.FontFactory]::new($depot)
$fonts28.LoadAllFonts($sprites28)
$fonts28.OnLanguageChange('简体中文')
$resolveFont=$fonts28.GetType().GetMethod('GetUsableFontForCharacter').CreateDelegate([System.Func[int,TaleWorlds.TwoDimension.Font]],$fonts28)
$brushes28=[TaleWorlds.GauntletUI.BrushFactory]::new($depot,'Brushes',$sprites28,$fonts28)
foreach($name in 'Base','LZ201Official','CareerInterface','YiGuMusterFolio'){$brushes28.LoadBrushFile($name)}
$gui=Join-Path $Module 'GUI'
[xml]$book=Get-Content -Raw -Encoding utf8 "$gui\Prefabs\YiGuMusterRoster.xml"
[xml]$atlasDoc=Get-Content -Raw -Encoding utf8 "$gui\YiGuMusterFolioSpriteData.xml"
[xml]$paintDoc=Get-Content -Raw -Encoding utf8 "$gui\Brushes\YiGuMusterFolio.xml"
if($fonts28.CurrentLanguage.DefaultFontName -ne 'simkai'){throw 'Unexpected Simplified Chinese font setup'}
$defaultFont=$brushes28.GetBrush('Official.Ink').DefaultStyle.Font
$displayFont=$brushes28.GetBrush('LZ201.Career.Clerical').DefaultStyle.Font
if($defaultFont.Name -ne 'simkai' -or $displayFont.Name -ne 'AlimamaDaoLiTi-Regular'){throw 'Unexpected YiGu brush mapping'}
$sheet=$atlasDoc.SpriteData.SpriteCategories.SpriteCategory
$image=[Drawing.Bitmap]::new("$gui\Folio\$($sheet.Name)_1.png")
$regions=[System.Collections.Generic.List[Drawing.Rectangle]]::new()
try{
    if(!$sprites28.SpriteCategories.ContainsKey($sheet.Name) -or $image.Width -ne [int]$sheet.SpriteSheetSize.Width -or $image.Height -ne [int]$sheet.SpriteSheetSize.Height){throw 'Unexpected atlas dimensions'}
    foreach($source in $atlasDoc.SpriteData.SpriteParts.SpritePart){
        $sprite=$sprites28.GetSprite($source.Name)
        $part=$sprite.SpritePart
        if(!$part -or $part.SheetID -ne 1 -or $part.Name -ne $source.Name){throw "Unresolved $($source.Name)"}
        $rect=[Drawing.Rectangle]::new($part.SheetX,$part.SheetY,$part.Width,$part.Height)
        $rect.Inflate(1,1)
        if($rect.Left -lt 0 -or $rect.Top -lt 0 -or $rect.Right -gt $image.Width -or $rect.Bottom -gt $image.Height){throw "Atlas bounds $rect"}
        foreach($other in $regions){if($rect.IntersectsWith($other)){throw "Atlas overlap $rect $other"}}
        $regions.Add($rect)
    }
    foreach($brush in $paintDoc.Brushes.Brush){
        $parsed=$brushes28.GetBrush($brush.Name)
        if($parsed.Name -ne $brush.Name -or $parsed.Styles.Count -lt 5){throw "Unregistered brush $($brush.Name)"}
        foreach($entry in $brush.Layers.BrushLayer){
            $found=$parsed.Layers | Where-Object Name -eq $entry.Name
            if(!$found -or $found.Sprite.Name -ne $entry.Sprite){throw "Brush sprite $($entry.Sprite)"}
        }
    }
}finally{$image.Dispose()}
Write-Output "PASS local resource depot loaded $($regions.Count) original sprites, $($paintDoc.Brushes.Brush.Count) custom brushes and both YiGu typefaces."
if(!(Test-Path -LiteralPath $Sample)){throw "Run Test.ps1 first to obtain $Sample"}
$views=Get-Content -Raw -Encoding utf8 $Sample|ConvertFrom-Json -AsHashtable
$errors28=[System.Collections.Generic.HashSet[string]]::new()
$readings=[System.Collections.Generic.HashSet[string]]::new()
$covered=[System.Collections.Generic.HashSet[string]]::new()
$screenRows=[System.Collections.Generic.List[object]]::new()
function Get-FolioValue([string]$name,$vm){
    if(!$name){return $null}
    if($name[0] -ne '@'){return $name}
    if(!$vm.Contains($name.Substring(1))){throw "Missing VM property $name on $key"}
    return $vm[$name.Substring(1)]
}
function Test-FolioText($node,$vm,[double]$width,[double]$height) {
    $s=[string](Get-FolioValue $node.GetAttribute('Text') $vm)
    if($s.Contains([char]0x3000)){[void]$errors28.Add("Missing U+3000 glyph in $key $s")}
    if([string]::IsNullOrWhiteSpace($s)){return}
    $pt=[int](Get-FolioValue $node.'Brush.FontSize' $vm)
    $type=$node.Brush
    $token="$type/$pt/$width/$height/$s"
    if(!$readings.Add($token)){return}
    $face=if($type -eq 'LZ201.Career.Clerical'){$displayFont}else{$defaultFont}
    if($pt -lt 18){[void]$errors28.Add("Small text $pt $s")}
    foreach($ch in $s.ToCharArray()){
        if([char]::IsWhiteSpace($ch)){continue}
        if(!$face.Characters.ContainsKey([int]$ch)){[void]$errors28.Add("No glyph $ch in $type for $key")}
    }
    foreach($factor in 1.0,0.6666667,0.5442177,2.0){
        $cw=[int][Math]::Floor($width*$factor)
        $ch=[int][Math]::Floor($height*$factor)
        $text=[TaleWorlds.TwoDimension.Text]::new($cw,$ch,$face,$resolveFont)
        $text.CurrentLanguage=$fonts28.CurrentLanguage
        $text.FontSize=$pt*$factor
        $text.Value=$s
        $size=$text.GetPreferredSize($true,$cw,$false,0,$sprites28,1)
        if($size.Y -gt $ch+1 -or $size.X -gt $cw+1){
            [void]$errors28.Add("$key $($node.GetAttribute('Text')) in $width x $height at $pt scale $factor needs $size vs $cw x $ch | $s")
            break
        }
    }
}
function Test-FolioView($node,$vm,$x,$y,$enabled=$true){
    if($node.IsVisible -eq 'false' -or ($node.IsVisible -like '@*' -and !(Get-FolioValue $node.IsVisible $vm))){return}
    if($node.IsEnabled -like '@*' -and !(Get-FolioValue $node.IsEnabled $vm)){$enabled=$false}
    $x+=[double](Get-FolioValue $node.PositionXOffset $vm)
    $y+=[double](Get-FolioValue $node.PositionYOffset $vm)
    $width=[double](Get-FolioValue $node.SuggestedWidth $vm)
    $height=[double](Get-FolioValue $node.SuggestedHeight $vm)
    if($node.LocalName -in 'ListPanel','NavigatableListPanel'){
        $rows=$vm[$node.DataSource.Trim('{}')]
        $cell=$node.SelectSingleNode('ItemTemplate/*[1]')
        $horiz=$node.'StackLayout.LayoutMethod' -like 'Horizontal*'
        $col=$x;$row=$y
        foreach($item in $rows){
            $col+=[double](Get-FolioValue $cell.MarginLeft $item)
            Test-FolioView $cell $item $col $row $enabled
            if($horiz){
                $col+=[double]$cell.SuggestedWidth+[double](Get-FolioValue $cell.MarginRight $item)
            }else{$row+=[double]$cell.SuggestedHeight}
        }
        if($col-$x -gt $width+.01 -or $row-$y -gt $height+.01){throw "$key list overflow $($node.DataSource)"}
        return
    }
    if($node.DataSource){$vm=$vm[$node.DataSource.Trim('{}')]}
    if($node.LocalName -eq 'TextWidget'){Test-FolioText $node $vm $width $height}
    if($enabled -and $node.LocalName -in 'ButtonWidget','EditableTextWidget'){
        $label=if($node.LocalName -eq 'ButtonWidget'){$node.'Command.Click'}else{$node.GetAttribute('Text')}
        [void]$covered.Add($label)
        $hit=[Drawing.RectangleF]::new($x,$y,$width,$height)
        if($width -lt 36 -or $height -lt 36){throw "Hit target too small $label"}
        foreach($other in $screenRows){
            if($hit.IntersectsWith($other.Rect)){throw "$key collision between $label $hit and $($other.Label) $($other.Rect)"}
        }
        $screenRows.Add([pscustomobject]@{Rect=$hit;Label=$label})
    }
    foreach($kid in $node.SelectNodes('Children/*')){Test-FolioView $kid $vm $x $y $enabled}
}
$folio=$book.SelectSingleNode("//*[@Id='RosterSheet']")
foreach($key in $views.Keys){
    $screenRows.Clear()
    Test-FolioView $folio $views[$key] 0 0
}
if($errors28.Count){
    if($Inspect){$errors28}else{throw ($errors28 -join [Environment]::NewLine)}
}else{
    Write-Output "PASS $($views.Count) views, $($readings.Count) unique texts at 4 native text scales and nonoverlapping controls."
}
$cmds=$book.SelectNodes('//ButtonWidget').'Command.Click'|Sort-Object -Unique
$untested=$cmds | Where-Object {!$covered.Contains($_)}
if($untested){Write-Output ("Unexercised buttons in sample views: "+($untested -join ', '))}
