# Offline layout proof only. It does not read any saved game, texture or character model.
param([string]$Root=(Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$raw=Get-Content "$Root\sample.html" -Raw
$data=([regex]::Match($raw,'const data=(\{.*?\});\r?\n')).Groups[1].Value |ConvertFrom-Json
$people=$data.people
[xml]$layout=Get-Content "$Root\Modules\YiGuMuster\GUI\Prefabs\YiGuMusterRoster.xml" -Raw
$groups=@($people | Group-Object unit|Sort-Object Count -Descending)
$labels=@("在队 $(@($people|Where-Object state -in '在队','负伤').Count)","驻军 $(@($people|Where-Object stationed).Count)","负伤 $(@($people|Where-Object wounded).Count)","阵亡 $(@($people|Where-Object state -eq '阵亡').Count)","离队 $(@($people|Where-Object state -in '离队','逃亡').Count)",'战绩排行','全册','已册封')
$entries=@($people | Sort-Object @{Expression='totalKills';Descending=$true},id | Select-Object -First 8)
$hero=$entries[0]
$state=@{
    Owner="$($data.title)  ·  累计登记 $($people.Count) 人"; Date=$data.date;GroupHeader="兵种  ·  $($groups.Count)"
    ListHeader="战绩排行  ·  $($people.Count) 人"; SortTitle="排序 · 击杀";HaveCard=$true;IsEmpty=$false;CanCommission=$false;CommissionLabel="已册封"
    Footer="版面示意    ·    此预览用姓氏代替游戏头像    ·    方向键选人    PgUp / PgDn 翻页    Esc 关闭"
    Sections=@($labels|ForEach-Object {@{Title=$_;Active=($_ -eq '战绩排行')}})
    Groups=@(@{Title='全部兵种';Subtitle="$($people.Count) 人   ·   负伤 $(@($people|Where-Object wounded).Count)";Mark='全';Active=$true;HasMark=$true})+
        @($groups|Select-Object -First 7|ForEach-Object {@{Title=$_.Name;Subtitle="$($_.Count) 人   ·   负伤 $(@($_.Group|Where-Object wounded).Count)";Active=$false;Mark=$_.Name.Substring(0,2);HasMark=$true}})
    Soldiers=@($entries|ForEach-Object {@{Title="$($_.name)   $($_.id.ToString('D4'))"; Subtitle=$_.unit;Mark=$_.name.Substring(0,1); Count="$($_.totalKills) 杀";Status=if($_.stationed){"$($_.postName)驻军"}else{$_.state};HasMark=$true;Active=($_.id -eq $hero.id)}})
    Card=@{Name=$hero.name;Unit="原 $($hero.unit)";Stamp=$hero.name.Substring(0,1); HasMark=$true; Number="军籍 $($hero.id.ToString('D4'))     $($hero.state)";
        Region="籍贯  $($hero.origin)（虚构）"; Days=$hero.days; Kills=$hero.kills;Estimates=$hero.estimatedKills; Bio=$hero.bio;
        Admission="$($hero.joined) 入册 · 初录为$($hero.start)"; HistoryTitle="战历 $($hero.battles) 场";
        Joined="入伍来源  $($hero.source)`n$($hero.service)"; Entry1=$hero.history[-1];Entry2=$hero.history[-2];Entry3=$hero.history[-3];HistoryPage='1 / 2';CanOlder=$true;CanNewer=$false}
    GroupPage="1 / $([Math]::Ceiling(($groups.Count+1)/8))";SoldierPage='1 / 4'
    HaveNextGroup=$groups.Count -ge 8;HavePreviousGroup=$false;HaveNext=$true;HavePrevious=$false
}
$bitmap=[Drawing.Bitmap]::new(1780,1022)
$gr=[Drawing.Graphics]::FromImage($bitmap)
$gr.Clear([Drawing.Color]::FromArgb(21,24,25))
$gr.TextRenderingHint='AntiAliasGridFit'
function Get-LayoutInk([string]$hex,[double]$factor=1){
    $hex=$hex.TrimStart('#')
    $c=[Convert]::ToUInt32($hex,16)
    return [Drawing.Color]::FromArgb([int](($c -band 255)*$factor),($c -shr 24) -band 255,($c -shr 16) -band 255,($c -shr 8) -band 255)
}
function Add-PaintBox($x,$y,$width,$height,[string]$fill,[string]$line=''){
    $brush=[Drawing.SolidBrush]::new((Get-LayoutInk $fill))
    $gr.FillRectangle($brush,$x,$y,$width,$height);$brush.Dispose()
    if($line){$pen=[Drawing.Pen]::new((Get-LayoutInk $line),1);$gr.DrawRectangle($pen,$x,$y,$width-1,$height-1);$pen.Dispose()}
}
function Add-LayoutText($x,$y,$width,$height,$text,$size,$color,$align='Center',$top=$false) {
    $fmt=[Drawing.StringFormat]::new()
    $fmt.Alignment=if($align -eq 'Left'){'Near'}elseif($align -eq 'Right'){'Far'}else{'Center'}
    $fmt.LineAlignment=if($top){'Near'}else{'Center'}
    $brush=[Drawing.SolidBrush]::new((Get-LayoutInk $color))
    $font=[Drawing.Font]::new("楷体",[float]$size,[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
    $area=[Drawing.RectangleF]::new($x,$y,$width,$height)
    $measured=$gr.MeasureString([string]$text,$font,[int]$width,$fmt)
    if($measured.Height -gt $height+2){Write-Output "Check height $($measured.Height) vs $height · $text"}
    $gr.DrawString([string]$text,$font,$brush,$area,$fmt)
    $brush.Dispose();$fmt.Dispose();$font.Dispose()
}
function Add-LayoutNode($item,$ctx,$px,$py){
    $x=$px+[int]$item.PositionXOffset;$y=$py+[int]$item.PositionYOffset
    $width=[int]$item.SuggestedWidth;$height=[int]$item.SuggestedHeight
    if($item.IsVisible -and !$ctx[$item.IsVisible.TrimStart('@')]){return}
    if($item.LocalName -eq 'NavigatableListPanel'){
        $items=$ctx[$item.DataSource.Trim('{}')]
        $tpl=$item.ItemTemplate.FirstChild
        foreach($row in $items){
            Add-LayoutNode $tpl $row $x $y
            if($item.'StackLayout.LayoutMethod' -like 'Horizontal*'){$x+=[int]$tpl.SuggestedWidth}else{$y+=[int]$tpl.SuggestedHeight}
        }
        return
    }
    if($item.DataSource){$ctx=$ctx[$item.DataSource.Trim('{}')]}
    if($item.Sprite -eq 'BlankWhiteSquare_9'){Add-PaintBox $x $y $width $height $item.Color}
    if($item.Sprite -like '*\canvas'){Add-PaintBox $x $y $width $height '624734FF'}
    if($item.Sprite -like '*\divider'){Add-PaintBox $x ($y+8) $width 2 'BFA067FF'}
    if($item.Sprite -like '*portrait_slot'){Add-PaintBox $x $y $width $height '293737FF' 'B69965FF';Add-PaintBox ($x+4) ($y+4) ($width-8) ($height-8) '262F30FF' '927A53FF'}
    if($item.Sprite -eq 'frame_9'){Add-PaintBox $x $y $width $height '00000000' 'D0AB6DFF';Add-PaintBox ($x-6) ($y-6) ($width+12) ($height+12) '00000000' '987653FF'}
    if($item.LocalName -eq 'ButtonWidget'){
        if($item.Brush -eq 'Popup.SelectionElement.Tuple'){Add-PaintBox ($x+2) ($y+2) ($width-4) ($height-4) '323937FF' '5F5441FF'}
        else {Add-PaintBox ($x+1) ($y+1) ($width-2) ($height-2) '48392CFF' 'B4945EFF'}
        if($item.Brush -eq 'Popup.CloseButton'){Add-LayoutText $x $y $width $height '×' 34 'E3BE84FF'}
    }
    if($item.LocalName -eq 'BrushWidget'){Add-PaintBox $x $y $width $height '181D1CFF' '90774FFF'}
    if($item.LocalName -eq 'EditableTextWidget'){Add-LayoutText $x $y $width $height '搜姓名、兵种、军籍、来源或经历' 23 'BEB29DFF' 'Left'}
    if($item.LocalName -eq 'TextWidget'){
        $value=$item.GetAttribute('Text')
        if($value.StartsWith('@')){$value=$ctx[$value.Substring(1)]}
        Add-LayoutText $x $y $width $height $value $item.'Brush.FontSize' $item.'Brush.FontColor' $item.'Brush.TextHorizontalAlignment' ($item.'Brush.TextVerticalAlignment' -eq 'Top')
    }
    foreach($child in $item.SelectNodes('Children/*')) {Add-LayoutNode $child $ctx $x $y}
    if($item.IsEnabled -like '@*' -and !$ctx[$item.IsEnabled.TrimStart('@')]){Add-PaintBox $x $y $width $height '10141579'}
}
try{
    Add-LayoutNode $layout.SelectSingleNode("//*[@Id='RosterSheet']") $state 30 30
    $bitmap.Save("$Root\layout.png",[Drawing.Imaging.ImageFormat]::Png)
}finally{$gr.Dispose();$bitmap.Dispose()}
