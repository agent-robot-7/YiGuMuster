# Run after Build, Test, Verify, VerifyFolio and Probe. Only the six
# files below go under Modules. Sample data and proofs stay outside it.
param([string]$Output=$PSScriptRoot)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$Output=[IO.Path]::GetFullPath($Output)
[void][IO.Directory]::CreateDirectory($Output)
$dest=Join-Path $Output ("check-"+[guid]::NewGuid().ToString('N').Substring(0,8))
$module='Modules/YiGuMuster'
$manifest=([xml](Get-Content -Raw -LiteralPath "$root/$module/SubModule.xml")).Module
$version=$manifest.Version.value
if($version -notmatch '^v\d+\.\d+\.\d+$' -or $manifest.Id.value -ne 'YiGuMuster'){throw 'Unexpected module metadata'}
$base=@('SubModule.xml','GUI/Prefabs/YiGuMusterRoster.xml','GUI/Brushes/YiGuMusterFolio.xml',
        'GUI/YiGuMusterFolioSpriteData.xml','GUI/Folio/ui_ygm_folio28_1.png')|ForEach-Object {"$module/$_"}
$docs=@('LICENSE.md','使用说明.md','compare.html','sample.html','origins.html')
$pictures=@(Get-ChildItem -LiteralPath "$root/previews" -Filter '*.webp' -File|Where-Object {$_.BaseName -notin 'hall-mentor','hall-school','hall-lesson'}|Sort-Object Name|ForEach-Object {"previews/$($_.Name)"})
if($pictures.Count -ne 205){throw "Expected 205 previews in $root/previews"}
foreach($item in 'v55-order','v55-sites','v55-reply','v55-major','v55-key','v54-orders','v54-march','v54-retreat','v53-letter','v53-inbox','v53-rule','v53-intel','v53-relief','v52-bounty','v51-merit','v51-detail','v51-rank','v51-battle','v51-rules','v51-file','v51-courses','v51-office','v51-letter','v51-heir','v51-will','v51-tree','deputy-candidates','deputy-order','deputy-active','v51-medical','v51-scout','v51-siege','v51-case','v51-roll','v51-supply','reunion51','reunion-pick51','officer','specialty','trained','officer-traits','service-roll','lessons','captains','colours','custom-banner','standards','founders','captain-roll','glory','camp-orders','livery','signals','merits','promotion-order','battle-drill','command-loss','memorial50','posthumous','old-guard','trait-guide','hall-duty','hall-start','hall-plan','hall-general','pick-person','generals','camp-teams','camp-add','camp-leaders','pick-multi','kit-name','personal-post'){
    if("previews/$item.webp" -cnotin $pictures){throw "Missing appointment preview $item"}
}
$sourceFiles=@('Build.ps1','Test.ps1','Verify.ps1','VerifyGui.ps1','VerifyFolio.ps1','Probe.ps1','Package.ps1',
'compatibility/CommandMigration.cs','compatibility/CrossStorage.cs','compatibility/CrossStorage.ps1',
'ui/Layout.mjs','ui/Officers50.mjs','ui/Preview.ps1','ui/Review.cjs','ui/EncodeProofs.cjs','ui/Report.html','ui/MakeArt.ps1','ui/Ink.cs','ui/AtlasBase43.cs','ui/Attributes43.mjs','ui/Campaign43.mjs','ui/MovieProbe.cs')
foreach($part in 'src','tests'){
    $sourceFiles+=Get-ChildItem -LiteralPath "$root/$part" -Filter '*.cs' -File|Sort-Object Name|ForEach-Object {"$part/$($_.Name)"}
}
foreach($source in $false,$true){
    $suffix=if($source){'-source'}else{''}
    $archive=Join-Path $Output "YiGuMuster-$version$suffix.zip"
    $entries=$docs+$pictures+$base
    if($source){$entries+=$sourceFiles}else{$entries+="$module/bin/Win64_Shipping_Client/YiGuMuster.dll"}
    $file=Join-Path $Output ([IO.Path]::GetRandomFileName()+'.zip')
    $zip=[IO.Compression.ZipFile]::Open($file,[IO.Compression.ZipArchiveMode]::Create)
    try{
        foreach($entry in $entries){
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,"$root/$entry",$entry,[IO.Compression.CompressionLevel]::Optimal)
        }
    }finally{$zip.Dispose()}
    [IO.Compression.ZipFile]::ExtractToDirectory($file,"$dest$suffix")
    foreach($entry in $entries){
        if((Get-FileHash -LiteralPath "$dest$suffix/$entry").Hash -ne (Get-FileHash -LiteralPath "$root/$entry").Hash){throw "Hash failed for $entry"}
    }
    $readme=Get-Content -Raw -LiteralPath "$dest$suffix/使用说明.md"
    foreach($item in [regex]::Matches($readme,'\]\(([^)]+)\)')){
        $link=$item.Groups[1].Value
        if($link -notmatch '^https?://' -and $link -cnotin $entries){throw "Broken README link $link"}
    }
    [IO.File]::Move($file,$archive,$true)
    Write-Output "$archive $($entries.Count) files $((Get-Item $archive).Length) bytes verified"
}
Write-Output $dest
