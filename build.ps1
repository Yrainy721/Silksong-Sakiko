#requires -Version 7.0
[CmdletBinding()]
param(
  [string]$GameRoot=$env:SILKSONG_ROOT,
  [switch]$UseExistingRig
)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
if(!$GameRoot){throw 'Pass -GameRoot or set SILKSONG_ROOT to the game folder.'}
$game=(Resolve-Path -LiteralPath $GameRoot).Path
$managed=Join-Path $game 'Hollow Knight Silksong_Data\Managed'
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$dest=Join-Path $root 'build\BepInEx\plugins\SakikoMotion'
$refs=@('mscorlib','System','System.Core','UnityEngine','UnityEngine.CoreModule',
  'UnityEngine.AnimationModule','UnityEngine.ImageConversionModule','UnityEngine.ParticleSystemModule',
  'UnityEngine.Physics2DModule','UnityEngine.AssetBundleModule','UnityEngine.IMGUIModule','UnityEngine.TextRenderingModule','Unity.InputSystem','TeamCherry.TK2D',
  'TeamCherry.SharedUtils','Assembly-CSharp','PlayMaker','netstandard') |
  ForEach-Object {Join-Path $managed "$_.dll"}
$refs+=Join-Path $game 'BepInEx\core\BepInEx.dll'
foreach($file in @($compiler)+$refs){if(!(Test-Path -LiteralPath $file -PathType Leaf)){throw "Missing $file"}}
$bank=Join-Path $dest 'Sakiko.skr'
if(!$UseExistingRig){
  & node (Join-Path $root 'tools/export.cjs')
  if($LASTEXITCODE){throw 'Rig export failed'}
  $data=Get-Content -LiteralPath (Join-Path $root 'work/motion.json') -Raw -Encoding UTF8 | ConvertFrom-Json
  if($data.version -ne '2.6.3' -or $data.sha256 -ine (Get-FileHash -LiteralPath $bank).Hash){throw 'Wrong rig version or hash'}
}else{
  # The public build also supports a C#-only workflow with the released rig.
  if((Get-FileHash -LiteralPath $bank).Hash -ne 'FBB575A3153905FB185C915514F0A912ECFCE4FC97C9249DD80B00159269EF4C'){
    throw 'Use Sakiko.skr from the v2.6.3 release or rebuild with the full exporter.'
  }
}
$flags=@('/nologo','/noconfig','/nostdlib','/optimize+','/target:library','/utf8output')
$lib=$refs | ForEach-Object {"/reference:$_"}
$src=@(Get-ChildItem -LiteralPath "$root\runtime","$root\unity" -File -Filter '*.cs' |
  Sort-Object FullName | ForEach-Object FullName)
$plugin=Join-Path $dest 'SakikoMotion.dll'
& $compiler $flags $lib "/out:$plugin" $src
if($LASTEXITCODE){throw 'Plugin build failed'}
if([Reflection.AssemblyName]::GetAssemblyName($plugin).Version.ToString() -ne '2.6.3.0'){throw 'Assembly version mismatch'}
Write-Output "Built Sakiko Motion v2.6.3 in $dest"
