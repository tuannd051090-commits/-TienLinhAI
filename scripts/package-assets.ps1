$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
$root='assets/characters/thanh-y'
$dist='dist/ThanhY-Assets'
$out='dist/ThanhY-DesignKit.zip'
New-Item -ItemType Directory -Force $dist | Out-Null
Copy-Item scripts/preview.cmd "$dist/Preview.cmd"
foreach($kind in 'starter','example','full'){
    $json=Get-Content "$root/animations.$kind.json" -Raw
    if(!(Test-Json -Json $json -SchemaFile "$root/animations.schema.json")){throw "Invalid $kind"}
}
$archive=[IO.Compression.ZipArchive]::new([IO.File]::Create("$PWD/$out"),[IO.Compression.ZipArchiveMode]::Create)
try{
    foreach($name in 'ASSET_SPEC.md',"$root/manifest.json","$root/animations.schema.json","$root/animations.starter.json","$root/animations.example.json","$root/animations.full.json"){
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,"$PWD/$name",$name) | Out-Null
    }
    foreach($dir in 'sprites','sheets','atlases'){$archive.CreateEntry("$root/$dir/") | Out-Null}
}finally{$archive.Dispose()}
