# Offline proof from the compiled view model and prefab. Original folio art and illustrative icons only.
# Offline portraits are the built-in surname fallback. Headings use Windows LiSu in this preview.
param([string]$Root=(Split-Path -Parent $PSScriptRoot),[string[]]$Only=@(),[switch]$NoArt,[string]$Destination=$Root,[single]$Zoom=1,[switch]$Strict)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$views=Get-Content -Raw "$Root\preview.json"|ConvertFrom-Json -AsHashtable
[xml]$layout=Get-Content "$Root\Modules\YiGuMuster\GUI\Prefabs\YiGuMusterRoster.xml" -Raw
$gui="$Root\Modules\YiGuMuster\GUI"
[xml]$atlasInfo=Get-Content "$gui\YiGuMusterFolioSpriteData.xml" -Raw
[xml]$brushInfo=Get-Content "$gui\Brushes\YiGuMusterFolio.xml" -Raw
$artDefs=@{}; $brushDefs=@{}
foreach($part in $atlasInfo.SpriteData.SpriteParts.SpritePart){$artDefs[$part.Name]=$part}
foreach($style in $brushInfo.Brushes.Brush){$brushDefs[$style.Name]=$style}
if(!$NoArt){$art=[Drawing.Bitmap]::new("$gui\Folio\ui_ygm_folio28_1.png")}
[void][IO.Directory]::CreateDirectory($Destination)
$warnings=[System.Collections.Generic.List[string]]::new()
$bitmap=[Drawing.Bitmap]::new([int](1860*$Zoom),[int](1056*$Zoom))
$gr=[Drawing.Graphics]::FromImage($bitmap)
$gr.Clear([Drawing.Color]::FromArgb(21,24,25))
$gr.TextRenderingHint='AntiAlias'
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
function Get-LayoutNumber([string]$value,$ctx){
    if(!$value){return 0.0}
    if($value.StartsWith('@')){
        $raw=$ctx[$value.Substring(1)]
        if($null -eq $raw){throw "Missing layout value $value"}
        $number=[double]$raw
    }else{$number=[double]$value}
    if(![double]::IsFinite($number)){throw "Non-finite layout value $value"}
    return $number
}
function Add-RotatedBox($item,$ctx,$x,$y,$width,$height){
    # Gauntlet pivots use fractions of local size. GDI+ also rotates clockwise in screen space.
    $ox=$width*(Get-LayoutNumber $item.PivotX $ctx)
    $oy=$height*(Get-LayoutNumber $item.PivotY $ctx)
    $angle=Get-LayoutNumber $item.Rotation $ctx
    $saved=$gr.Save()
    $brush=[Drawing.SolidBrush]::new((Get-LayoutInk $item.Color))
    try{
        $gr.SmoothingMode='AntiAlias'
        $gr.TranslateTransform(($x+$ox),($y+$oy))
        $gr.RotateTransform($angle)
        $gr.FillRectangle($brush,[single](-$ox),[single](-$oy),[single]$width,[single]$height)
    }finally{$gr.Restore($saved);$brush.Dispose()}
}
function Add-LayoutText($x,$y,$width,$height,$text,$size,$color,$align='Center',$top=$false,$clerical=$false) {
    if([string]::IsNullOrWhiteSpace($text)){return}
    $fmt=[Drawing.StringFormat]::GenericTypographic.Clone()
    $fmt.FormatFlags=$fmt.FormatFlags -band (-bnot [int][Drawing.StringFormatFlags]::NoClip)
    $fmt.Alignment=if($align -eq 'Left'){'Near'}elseif($align -eq 'Right'){'Far'}else{'Center'}
    $fmt.LineAlignment=if($top){'Near'}else{'Center'}
    $brush=[Drawing.SolidBrush]::new((Get-LayoutInk $color))
    $face=if($clerical){"隶书"}else{"楷体"}
    $font=[Drawing.Font]::new($face,[float]$size,[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
    $area=[Drawing.RectangleF]::new($x,$y,$width,$height)
    $measured=$gr.MeasureString([string]$text,$font,[int]$width,$fmt)
    if($measured.Height -gt $height+2){
        $problem="$view [$x,$y $width x $height] needs $([int]$measured.Height) · $text"
        $warnings.Add($problem)
        if(!$Strict){Write-Output $problem}
    }
    $gr.DrawString([string]$text,$font,$brush,$area,$fmt)
    $brush.Dispose();$fmt.Dispose();$font.Dispose()
}
function Add-Illustration([string]$name,$x,$y,$width,$height){
    if($NoArt){return}
    $part=$artDefs[$name]
    if(!$part){throw "Bad sprite $name"}
    $bounds=[Drawing.Rectangle]::new($x,$y,$width,$height)
    $gr.DrawImage($art,$bounds,[float]$part.SheetX,[float]$part.SheetY,[float]$part.Width,[float]$part.Height,[Drawing.GraphicsUnit]::Pixel)
}
# The native skill widget renders its own sprites in-game. These independent
# silhouettes only stand in for it when proofing the sheet without the game.
function Add-EmblemPath([Drawing.Brush]$ink,[single[]]$xy,[single]$stroke=0) {
    [Drawing.PointF[]]$points=for($i=0;$i -lt $xy.Length;$i+=2){
        [Drawing.PointF]::new($xy[$i],$xy[$i+1])
    }
    if(!$stroke){$gr.FillPolygon($ink,$points);return}
    $pen=[Drawing.Pen]::new($ink,$stroke)
    try{
        $pen.StartCap=$pen.EndCap='Round'
        $pen.LineJoin='Round'
        $gr.DrawLines($pen,$points)
    }finally{$pen.Dispose()}
}
function Add-SkillEmblem([string]$skill,$x,$y,$width,$height){
    # Shared 96-unit canvas, with dark cutouts to keep small shapes legible.
    $saved=$gr.Save()
    $ivory=[Drawing.SolidBrush]::new((Get-LayoutInk 'F5ECD4FF'))
    $amber=[Drawing.SolidBrush]::new((Get-LayoutInk 'E1AF65FF'))
    $cut=[Drawing.SolidBrush]::new((Get-LayoutInk '192D2BFF'))
    try{
        $gr.SmoothingMode='AntiAlias'
        $gr.TranslateTransform($x,$y)
        $gr.ScaleTransform(($width/96),($height/96))
        switch($skill){
            'OneHanded' {
                Add-EmblemPath $ivory 29,55,54,36,70,21,79,9,77,23,71,33,58,47,38,64
                Add-EmblemPath $amber 29,64,16,78 8
                Add-EmblemPath $amber 21,47,46,72 6
                $gr.FillEllipse($ivory,9,74,12,12)
            }
            'TwoHanded' {
                Add-EmblemPath $ivory 48,5,58,23,55,57,41,57,38,23
                Add-EmblemPath $cut 48,23,48,51 3
                Add-EmblemPath $amber 20,64,27,55,69,55,76,64,62,61,34,61
                Add-EmblemPath $amber 48,59,48,80 8
                Add-EmblemPath $ivory 48,75,56,82,48,90,40,82
            }
            'Polearm' {
                Add-EmblemPath $amber 17,80,63,34 6
                Add-EmblemPath $ivory 85,10,72,39,56,43,53,33
                Add-EmblemPath $amber 45,34,62,51 5
                Add-EmblemPath $ivory 45,40,32,39,15,52,31,48,38,50
                Add-EmblemPath $ivory 9,88,14,75,22,82
            }
            'Bow' {
                Add-EmblemPath $ivory 28,12,10,48,28,84 3
                Add-EmblemPath $amber 26,10,34,21,51,30,60,43,60,53,51,66,34,75,26,86 6
                Add-EmblemPath $ivory 11,48,74,48 4
                Add-EmblemPath $ivory 90,48,70,39,73,48,70,57
            }
            'Crossbow' {
                Add-EmblemPath $ivory 12,44,48,66,84,44 3
                Add-EmblemPath $amber 11,46,15,36,33,29,63,29,81,36,85,46 6
                Add-EmblemPath $amber 40,27,56,27,53,69,57,84,39,84,43,69
                Add-EmblemPath $cut 48,29,48,64 8
                Add-EmblemPath $ivory 48,18,48,60 4
                Add-EmblemPath $ivory 48,5,39,22,57,22
            }
            'Throwing' {
                foreach($d in -14,14){
                    $offset=$gr.Save()
                    $gr.TranslateTransform($d,$d)
                    Add-EmblemPath $amber 27,69,56,40 5
                    Add-EmblemPath $ivory 76,20,64,44,51,45,52,32
                    Add-EmblemPath $ivory 19,77,21,65,35,56,33,63,40,61,32,74
                    $gr.Restore($offset)
                }
            }
            'Riding' {
                Add-EmblemPath $amber 48,19,67,23,80,41,85,63,81,83,67,83,72,61,67,40
                Add-EmblemPath $ivory 36,25,35,10,46,19,56,9,55,24,64,38,68,53,63,73,67,83,22,83,32,70,46,59,47,49,38,55,22,59,15,55,12,48,26,34,25,30
                Add-EmblemPath $cut 32,41,53,32,57,48,46,60 3
                Add-EmblemPath $cut 35,31,44,28,41,34,35,35
                Add-EmblemPath $amber 19,41,29,57 4
                Add-EmblemPath $amber 22,83,67,83 4
            }
            'Athletics' {
                $gr.FillEllipse($ivory,51,9,17,17)
                Add-EmblemPath $amber 18,43,35,29,53,34,65,48,82,37 7
                Add-EmblemPath $ivory 48,27,60,35,45,54,63,61,53,86,45,83,50,67,30,60,31,50
                Add-EmblemPath $ivory 35,55,21,67,10,52 8
            }
            'Crafting' {
                Add-EmblemPath $amber 30,24,69,42 10
                Add-EmblemPath $ivory 13,37,28,5,46,13,31,45
                Add-EmblemPath $ivory 8,50,84,50,84,60,66,63,56,72,68,79,68,84,26,84,26,79,38,72,29,63,18,61
            }
            'Scouting' {
                Add-EmblemPath $ivory 5,48,19,35,35,26,48,24,61,26,77,35,91,48,77,61,61,70,48,72,35,70,19,61
                $gr.FillEllipse($cut,27,27,42,42)
                $gr.FillEllipse($amber,32,32,32,32)
                $gr.FillEllipse($cut,39,39,18,18)
                $gr.FillEllipse($ivory,48,37,10,10)
            }
            'Tactics' {
                Add-EmblemPath $ivory 18,78,18,56,25,43,47,35,63,33,75,21 6
                Add-EmblemPath $ivory 84,10,62,16,78,32
                Add-EmblemPath $amber 77,78,77,64,65,54,51,54 6
                Add-EmblemPath $amber 37,54,54,44,54,64
                Add-EmblemPath $amber 15,13,29,27 5
                Add-EmblemPath $amber 29,13,15,27 5
                $gr.FillEllipse($ivory,10,69,16,16)
                $gr.FillEllipse($amber,69,69,16,16)
            }
            'Roguery' {
                Add-EmblemPath $amber 15,36,28,17,47,9,70,18,82,37,47,29
                Add-EmblemPath $ivory 10,39,28,33,48,38,68,33,86,39,80,56,65,63,48,54,31,63,16,56
                Add-EmblemPath $cut 20,42,39,47,36,53,26,51
                Add-EmblemPath $cut 76,42,57,47,60,53,70,51
                Add-EmblemPath $amber 25,66,34,67,48,60,62,67,71,66,48,85
            }
            'Charm' {
                Add-EmblemPath $ivory 7,42,16,27,31,17,48,14,65,17,80,27,89,42,66,62,59,55,48,52,37,55,30,62
                foreach($tip in 17,33,48,63,79){
                    $top=25+[math]::Abs(48-$tip)*0.5
                    Add-EmblemPath $amber 48,77,$tip,$top 3
                }
                $gr.FillEllipse($amber,42,71,12,12)
            }
            'Leadership' {
                Add-EmblemPath $amber 25,16,25,85 6
                Add-EmblemPath $amber 25,5,34,18,16,18
                Add-EmblemPath $ivory 31,21,47,19,68,27,86,23,76,39,86,55,67,60,46,52,31,54
                Add-EmblemPath $amber 53,26,64,39,53,49,42,37
                Add-EmblemPath $cut 53,33,58,39,53,43,48,37
            }
            'Trade' {
                foreach($pos in @(@(46,11),@(11,20),@(33,46))){
                    $a,$b=$pos
                    $gr.FillEllipse($cut,($a-3),($b-3),46,46)
                    $gr.FillEllipse($amber,$a,$b,40,40)
                    $gr.FillEllipse($cut,($a+4),($b+4),32,32)
                    $gr.FillEllipse($ivory,($a+7),($b+7),26,26)
                    $gr.FillRectangle($cut,($a+15),($b+15),10,10)
                }
            }
            'Steward' {
                Add-EmblemPath $amber 48,17,48,78 6
                Add-EmblemPath $amber 12,30,48,22,84,30 5
                $gr.FillEllipse($amber,42,10,12,12)
                Add-EmblemPath $amber 26,82,36,74,60,74,70,82
                foreach($d in 20,76){
                    Add-EmblemPath $ivory ($d-13),54,$d,29,($d+13),54 3
                    Add-EmblemPath $ivory ($d-16),53,($d+16),53,($d+8),63,($d-8),63
                }
            }
            'Medicine' {
                Add-EmblemPath $amber 49,55,60,26,79,10,84,13,68,34,59,55
                Add-EmblemPath $ivory 10,48,86,48,83,61,75,70,61,75,66,82,30,82,35,75,21,70,13,61
                Add-EmblemPath $cut 16,56,80,56 3
                Add-EmblemPath $amber 43,45,31,42,21,31,18,16,32,21,41,31
                Add-EmblemPath $amber 47,42,44,27,52,16,56,31
            }
            'Engineering' {
                $gr.TranslateTransform(48,48)
                foreach($tooth in 1..8){
                    $gr.FillRectangle($ivory,-7,-40,14,14)
                    $gr.RotateTransform(45)
                }
                $gr.FillEllipse($ivory,-31,-31,62,62)
                $gr.FillEllipse($cut,-23,-23,46,46)
                $gr.FillEllipse($amber,-17,-17,34,34)
                $gr.FillEllipse($cut,-9,-9,18,18)
            }
            default {throw "Unknown skill emblem '$skill'"}
        }
    }finally{
        $gr.Restore($saved)
        $ivory.Dispose();$amber.Dispose();$cut.Dispose()
    }
}
function Add-LayoutNode($item,$ctx,$px,$py){
    if($item.IsVisible -eq 'false' -or ($item.IsVisible -like '@*' -and !$ctx[$item.IsVisible.Substring(1)])){return}
    $x=$px+(Get-LayoutNumber $item.PositionXOffset $ctx)
    $y=$py+(Get-LayoutNumber $item.PositionYOffset $ctx)
    $width=Get-LayoutNumber $item.SuggestedWidth $ctx
    $height=Get-LayoutNumber $item.SuggestedHeight $ctx
    if($item.SuggestedWidth -in '@LengthA','@LengthB' -and ($width -lt 0 -or $width -gt 816)){throw "Invalid line length $width"}
    if($item.LocalName -in 'ListPanel','NavigatableListPanel'){
        $items=$ctx[$item.DataSource.Trim('{}')]
        $tpl=$item.SelectSingleNode('ItemTemplate/*[1]')
        foreach($row in $items){
            $x+=Get-LayoutNumber $tpl.MarginLeft $row
            Add-LayoutNode $tpl $row $x $y
            $x+=Get-LayoutNumber $tpl.MarginRight $row
            if($item.'StackLayout.LayoutMethod' -like 'Horizontal*'){$x+=Get-LayoutNumber $tpl.SuggestedWidth $row}else{$y+=Get-LayoutNumber $tpl.SuggestedHeight $row}
        }
        return
    }
    if($item.DataSource){$ctx=$ctx[$item.DataSource.Trim('{}')]}
    if($item.LocalName -eq 'SkillIconVisualWidget'){
        $skill=$item.GetAttribute('SkillId')
        if($skill.StartsWith('@')){$skill=$ctx[$skill.Substring(1)]}
        Add-SkillEmblem $skill $x $y $width $height
    }
    if($item.Sprite -like 'ygm28_*'){Add-Illustration $item.Sprite $x $y $width $height}
    if($item.Sprite -eq 'BlankWhiteSquare_9' -and $width -gt 0 -and $height -gt 0){
        if($item.HasAttribute('Rotation')){Add-RotatedBox $item $ctx $x $y $width $height}
        else{Add-PaintBox $x $y $width $height $item.Color}
    }
    $disabled=($item.IsEnabled -like '@*' -and !$ctx[$item.IsEnabled.TrimStart('@')])
    if($item.LocalName -in 'ButtonWidget','BrushWidget'){
        $definition=$brushDefs[$item.Brush]
        if(!$definition){throw "Unknown brush $($item.Brush)"}
        $style=if($disabled){3}else{0}
        $props=@($definition.Styles.Style[$style].BrushLayer)
        Add-PaintBox $x $y $width $height $props[0].Color
        foreach($lt in $definition.Layers.BrushLayer){
            if($lt.Sprite -like 'ygm28_*'){Add-Illustration $lt.Sprite $x $y $width $height}
        }
    }
    if($item.LocalName -eq 'EditableTextWidget'){
        $value=$item.GetAttribute('Text')
        if($value.StartsWith('@')){$value=$ctx[$value.Substring(1)]}
        $ink=if($item.Brush -eq 'YGM28.Pen'){'202E29FF'}else{'F7E3BAFF'}
        if(!$value){
            $value=$item.GetAttribute('DefaultSearchText')
            if($value.StartsWith('@')){$value=$ctx[$value.Substring(1)]}
            $ink=if($item.Brush -eq 'YGM28.Pen'){'68543AFF'}else{'BEB29DFF'}
        }
        Add-LayoutText $x $y $width $height $value $item.'Brush.FontSize' $ink 'Left'
    }
    if($item.LocalName -eq 'TextWidget'){
        $value=$item.GetAttribute('Text')
        if($value.StartsWith('@')){$value=$ctx[$value.Substring(1)]}
        $size=Get-LayoutNumber $item.'Brush.FontSize' $ctx
        Add-LayoutText $x $y $width $height $value $size $item.'Brush.FontColor' $item.'Brush.TextHorizontalAlignment' ($item.'Brush.TextVerticalAlignment' -eq 'Top') ($item.Brush -eq 'LZ201.Career.Clerical')
    }
    if($item.Id -eq 'World43'){$savedMap=$gr.Save();$gr.SetClip([Drawing.RectangleF]::new($x,$y,$width,$height))}
    foreach($child in $item.SelectNodes('Children/*')) {Add-LayoutNode $child $ctx $x $y}
    if($item.Id -eq 'World43'){$gr.Restore($savedMap)}
    if($disabled){
        $veil=if($item.Brush -in 'YGM28.Day','YGM28.Tan'){'EFE2C780'}else{'16252575'}
        Add-PaintBox $x $y $width $height $veil
    }
}
try{
    foreach($view in $views.Keys){
        if($Only.Count -and $view -notin $Only){continue}
        $gr.ResetTransform()
        $gr.ScaleTransform($Zoom,$Zoom)
        $gr.Clear([Drawing.Color]::FromArgb(13,19,20))
        $state=$views[$view]
        $state.PlainArt=$NoArt.IsPresent
        Add-LayoutNode $layout.SelectSingleNode("//*[@Id='RosterSheet']") $state 30 30
        $bitmap.Save("$Destination\$view.png",[Drawing.Imaging.ImageFormat]::Png)
    }
    if(!$Only.Count){
        $gr.Dispose();$bitmap.Dispose()
        $bitmap=[Drawing.Bitmap]::new(1404,914)
        $gr=[Drawing.Graphics]::FromImage($bitmap)
        $gr.TextRenderingHint='AntiAlias'
        $gr.Clear([Drawing.Color]::FromArgb(13,19,20))
        $gr.TranslateTransform(-391,-92)
        Add-LayoutNode $layout.SelectSingleNode("//*[@Id='RosterSheet']") $views["dossier"] 0 0
        $bitmap.Save("$Destination\dossier-focus.png",[Drawing.Imaging.ImageFormat]::Png)
    }
}finally{$gr.Dispose();$bitmap.Dispose();if($art){$art.Dispose()}}
if($Strict -and $warnings.Count){throw ($warnings -join [Environment]::NewLine)}
