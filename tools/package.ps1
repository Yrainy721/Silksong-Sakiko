#requires -Version 7.0
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$bin=Join-Path $root 'build\BepInEx\plugins\SakikoMotion'
$out=Join-Path $root 'output'
[void][IO.Directory]::CreateDirectory($out)
$zip=Join-Path $out 'Silksong-Sakiko-v2.10.4-EightCrests.zip'
$entries=@('SakikoMotion.dll','Sakiko.skr')
foreach($f in $entries){
  if(!(Test-Path -LiteralPath (Join-Path $bin $f) -PathType Leaf)){throw "Missing $f. Run build.ps1 first."}
}
if([Reflection.AssemblyName]::GetAssemblyName((Join-Path $bin 'SakikoMotion.dll')).Version.ToString() -ne '2.10.4.0'){throw 'Build v2.10.4 before packaging'}
$arc=[IO.Compression.ZipFile]::Open($zip,[IO.Compression.ZipArchiveMode]::Create)
try{
  foreach($f in $entries){
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($arc,(Join-Path $bin $f),"BepInEx/plugins/SakikoMotion/$f",[IO.Compression.CompressionLevel]::Optimal)
  }
}finally{$arc.Dispose()}
$arc=[IO.Compression.ZipFile]::OpenRead($zip)
try{
  if($arc.Entries.Count -ne 2){throw 'Player ZIP must have exactly the two runtime files'}
  foreach($f in $entries){
    $handle=$arc.GetEntry("BepInEx/plugins/SakikoMotion/$f").Open()
    try{$digest=(Get-FileHash -InputStream $handle).Hash}finally{$handle.Dispose()}
    if($digest -ne (Get-FileHash -LiteralPath (Join-Path $bin $f)).Hash){throw "Package mismatch $f"}
  }
}finally{$arc.Dispose()}
Get-FileHash -LiteralPath $zip | Format-List Algorithm,Hash,Path
