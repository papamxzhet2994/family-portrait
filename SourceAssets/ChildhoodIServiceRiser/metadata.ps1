param([string]$RepoRoot,[string]$Output)
$ErrorActionPreference='Stop'
$template=Join-Path $RepoRoot 'Assets\_Game\Resources\ChildhoodIFurniture\BedsideCabinet'
function GuidFor([string]$name) {
 $bytes=[System.Text.Encoding]::UTF8.GetBytes("FAMILY-PORTRAIT/ChildhoodIFurniture/ChildhoodIServiceRiser/$name")
 return ([Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData($bytes))).ToLower().Substring(0,32)
}
function WriteAsset([string]$path,[string]$text) {[IO.File]::WriteAllText($path,$text,[Text.UTF8Encoding]::new($false))}
$matGuid=GuidFor 'FPR_ChildhoodIServiceRiser.mat';$albGuid=GuidFor 'RiserAlbedo.png';$surfGuid=GuidFor 'RiserSurface.png';$modelGuid=GuidFor 'Model.fbx';$folderGuid=GuidFor 'folder'
$mat=(Get-Content (Join-Path $template 'FPR_BedsideCabinet.mat') -Raw).Replace('FPR_BedsideCabinet','FPR_ChildhoodIServiceRiser').Replace('0c294dbe233c40c88e1da220abba866c',$albGuid).Replace('f25e877cada148df94669c55c87b0fb8',$surfGuid)
WriteAsset (Join-Path $Output 'FPR_ChildhoodIServiceRiser.mat') $mat
$meta=(Get-Content (Join-Path $template 'FPR_BedsideCabinet.mat.meta') -Raw).Replace('e2740fc00f1a4c1fb1ffc71373dfe805',$matGuid)
WriteAsset (Join-Path $Output 'FPR_ChildhoodIServiceRiser.mat.meta') $meta
$meta=(Get-Content (Join-Path $template 'Model.fbx.meta') -Raw).Replace('9104355f0b18467b928a1558810104e2',$modelGuid).Replace('FPR_BedsideCabinet','FPR_ChildhoodIServiceRiser').Replace('e2740fc00f1a4c1fb1ffc71373dfe805',$matGuid)
WriteAsset (Join-Path $Output 'Model.fbx.meta') $meta
foreach($f in @('Albedo','Surface')) {
 $oldGuid=if($f -eq 'Albedo'){'0c294dbe233c40c88e1da220abba866c'}else{'f25e877cada148df94669c55c87b0fb8'}
 $newGuid=if($f -eq 'Albedo'){$albGuid}else{$surfGuid}
 $meta=(Get-Content (Join-Path $template "Walnut$f.png.meta") -Raw).Replace($oldGuid,$newGuid).Replace('maxTextureSize: 1024','maxTextureSize: 2048').Replace('nPOTScale: 0','nPOTScale: 0')
 WriteAsset (Join-Path $Output "Riser$f.png.meta") $meta
}
$meta=(Get-Content ($template+'.meta') -Raw).Replace('e965ef51335c4789ac729e0de2972090',$folderGuid)
WriteAsset ($Output+'.meta') $meta
