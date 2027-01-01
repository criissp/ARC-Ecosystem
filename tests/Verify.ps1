$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$version=(Get-Content "$root\VERSION" -Raw).Trim()
$exe=Get-Item "$root\dist\Suite\Suite.exe"
if($exe.VersionInfo.ProductName -ne 'ARC Ecosystem' -or $exe.VersionInfo.ProductVersion -ne $version){throw 'Suite version mismatch'}
foreach($f in @('dist\Island\ArcIsland.exe','dist\MusicBrand\MusicBrand.exe','dist\Identity\ArcIdentity.exe','dist\Island\Island.xaml','dist\Island\Center.xaml','config\widgets.json','config\led.json')){if(!(Test-Path "$root\$f")){throw "Missing $f"}}
Add-Type -AssemblyName PresentationFramework
foreach($f in 'Island','Center'){[xml]$xml=Get-Content "$root\src\Island\$f.xaml" -Raw; if($xml.DocumentElement.LocalName -ne 'Window'){throw 'Invalid XAML'}}
$cfg=Get-Content "$root\config\widgets.json" -Raw|ConvertFrom-Json
if(!$cfg.desktop.enabled -or $cfg.desktop.widgets.Count -lt 3 -or $cfg.desktop.icons){throw 'Invalid widget defaults'}
$led=Get-Content "$root\config\led.json" -Raw|ConvertFrom-Json
if($led.Width -lt 1 -or $led.Width -gt 22){throw 'Invalid LED defaults'}
$files=Get-ChildItem "$root\src","$root\config" -Recurse -File|Where-Object{$_.Extension -in '.cs','.xaml','.json','.yml','.template','.css'}
if($files|Select-String -Pattern '(?i)[A-Z]:\\+Users\\|BEGIN (RSA |OPENSSH )?PRIVATE KEY|ghp_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,}'){throw 'Private data found'}
$theme=Join-Path $root 'config\seelen\arc-liquid'
if(!(Test-Path "$theme\apps-menu.css") -or (Get-Content "$theme\metadata.yml" -Raw) -notmatch '"@seelen/apps-menu": !include apps-menu.css'){throw 'Applications menu theme not registered'}
$css=Get-Content "$theme\apps-menu.css" -Raw
if($css -notmatch '\.apps-menu\s*\{' -or $css -notmatch 'rgba\(14,23,37,\.42\)' -or $css -notmatch 'backdrop-filter: blur'){throw 'Apps menu glass missing'}
& "$root\tests\Identity.ps1"
& "$root\Install.ps1" -WhatIf
Write-Host "ARC $version build/configuration verification passed."
