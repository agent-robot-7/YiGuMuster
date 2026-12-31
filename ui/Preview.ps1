# Offline proof from the compiled view model and prefab. Only original folio art is drawn.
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
