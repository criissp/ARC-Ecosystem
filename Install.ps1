[CmdletBinding(SupportsShouldProcess)]
param([switch]$SkipDependencies,[switch]$NoStartup,[switch]$SkipSeelenTheme,[switch]$UsePatchedNorbanner)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$local=[Environment]::GetFolderPath('LocalApplicationData')
$roaming=[Environment]::GetFolderPath('ApplicationData')
$menu=Join-Path ([Environment]::GetFolderPath('Programs')) 'ARC Ecosystem'
$startup=[Environment]::GetFolderPath('Startup')
$arc=Join-Path $local 'ARC Identity'
$links=Join-Path $arc 'Links'
$cache=Join-Path $arc 'Downloads'
if($WhatIfPreference){Write-Host "Would install ARC $((Get-Content "$root\VERSION" -Raw).Trim()) in $arc, its nine launchers and official apps; no user data copied.";return}
if(-not $PSCmdlet.ShouldProcess($arc,'Install ARC Ecosystem (Windows 10/11 x64)')){return}
$dirs=@($arc,$links,$cache,$menu,"$arc\Suite","$arc\Island","$arc\Music","$arc\Monitor")
$dirs|ForEach-Object{New-Item -ItemType Directory -Path $_ -Force|Out-Null}
if(!(Test-Path "$root\dist\Suite\Suite.exe") -or !(Test-Path "$root\dist\Island\ArcIsland.exe") -or !(Test-Path "$root\dist\Identity\ArcIdentity.exe")){& "$root\Build.ps1"}
# Never overwrite live settings; back up existing settings before theme changes.
function Copy-New($source,$dest){if(!(Test-Path -LiteralPath $dest)){Copy-Item -LiteralPath $source -Destination $dest}}
function Download-Verified($url,$sha,$name){
    $target=Join-Path $cache $name
    if(!(Test-Path -LiteralPath $target)){Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $target}
    if((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -ne $sha){throw "SHA256 mismatch: $name. Delete the cached file and try again."}
    return $target
}
function Install-Official($id){
    & winget install --exact --id $id --source winget
    if($LASTEXITCODE -notin 0,-1978335189,-1978335186){Write-Warning "Check installer result for $id ($LASTEXITCODE)."}
}
if(!$SkipDependencies){
    if(!(Get-Command winget -ErrorAction SilentlyContinue)){throw 'Install Microsoft App Installer (winget) first.'}
    @('Seelen.SeelenUI','Playnite.Playnite','LocalSend.LocalSend','QL-Win.QuickLook','xanderfrangos.twinkletray','File-New-Project.EarTrumpet')|ForEach-Object{Install-Official $_}
    $nor=Download-Verified 'https://github.com/NobodyNot543/Norbanner/releases/download/v0.2.45/Norbanner-Setup.exe' 'acf63cb6338d74618b74aa3741d976cf52abedcb4d409d8377ef46174ba384bc' 'Norbanner-Setup.exe'
    if(!(Test-Path "$local\Programs\Norbanner\norbanner.exe")){Start-Process -FilePath $nor -Wait}
    $rustify=Download-Verified 'https://github.com/Davidonchik/rustify/releases/download/v0.2.3/Rustify-0.2.3-windows-x86_64.exe' '0d555a24f3573977a6d7b282e39cc06fdb76867211e3e1ba6673efafa411a0c7' 'Rustify-0.2.3.exe'
    # The verified upstream portable binary is copied intact; local ARC Identity restores branding when safe.
    Copy-New $rustify "$arc\Music\Arc.exe"
    $argus=Download-Verified 'https://github.com/Ray-lea/Argus/releases/download/v0.10.1/Argus_0.10.1_x64.exe' '812d1f60254ccd0c14a24a18b55605aa0f109dde2b6a08b99feb15e0d8238a54' 'Argus_0.10.1_x64.exe'
    Copy-New $argus "$arc\Monitor\argus.exe"
}
if($UsePatchedNorbanner){
    Write-Host 'Building the ARC patch locally; requires Git, Rust/MSVC and Visual Studio C++ Build Tools.'
    $norDir=Join-Path $local 'Programs\Norbanner'
    $stock=Join-Path $norDir 'norbanner.exe'
    if(!(Test-Path -LiteralPath $stock)){throw 'Install stock Norbanner 0.2.45 first.'}
    & "$root\Build-Norbanner.ps1" -Destination "$arc\Norbanner"
    foreach($p in Get-Process norbanner -ErrorAction SilentlyContinue){try{if($p.Path -eq $stock){Stop-Process -Id $p.Id}}catch{Write-Warning $_}}
    Copy-New $stock "$stock.before-arc.bak"
    Copy-Item -LiteralPath "$arc\Norbanner\norbanner.exe" -Destination $stock -Force
}
# Preserve user settings while updating source-built ARC helpers.
foreach($process in Get-Process Suite,ArcIsland -ErrorAction SilentlyContinue){
    try{if($process.Path.StartsWith($arc+'\',[StringComparison]::OrdinalIgnoreCase)){Stop-Process -Id $process.Id}}catch{Write-Warning $_}
}
Copy-Item "$root\dist\Suite\*" "$arc\Suite" -Force
Copy-Item "$root\dist\Island\*" "$arc\Island" -Force
Copy-Item "$root\dist\Identity\ArcIdentity.exe" "$arc\ArcIdentity.exe" -Force
Copy-New "$root\config\led.json" "$arc\Island\led.json"
Copy-New "$root\config\widgets.json" "$arc\Island\widgets.json"
Copy-New "$root\assets\Reactor.png" "$arc\Reactor.png"
Copy-New "$root\assets\Reactor.ico" "$arc\Reactor.ico"
Copy-Item "$root\VERSION" "$arc\VERSION" -Force
$ws=New-Object -ComObject WScript.Shell
function Shortcut($path,$target,$args='',$icon=''){
    $l=$ws.CreateShortcut($path);$l.TargetPath=$target;$l.Arguments=$args
    if($icon){$l.IconLocation=$icon+',0'}
    $l.Save()
}
function Existing($paths){foreach($p in $paths){if($p -and (Test-Path -LiteralPath $p)){return $p}};return $paths[0]}
$apps=[ordered]@{
  'Desktop'=@("$local\Microsoft\WindowsApps\slu.exe",'settings')
  'Music'=@("$arc\Music\Arc.exe",'')
  'Monitor'=@((Existing @("$arc\Monitor\argus.exe","$local\rustyard\apps\argus\argus.exe")),'')
  'Gaming'=@((Existing @("$local\Playnite\Playnite.DesktopApp.exe","$env:ProgramFiles\Playnite\Playnite.DesktopApp.exe")),'')
  'AirDrop'=@((Existing @("$local\Programs\LocalSend\localsend_app.exe","$env:ProgramFiles\LocalSend\localsend_app.exe")),'')
  'Preview'=@((Existing @("$local\Programs\QuickLook\QuickLook.exe","$env:ProgramFiles\QuickLook\QuickLook.exe")),'')
  'Control'=@((Existing @("$local\Programs\twinkle-tray\Twinkle Tray.exe","$env:ProgramFiles\Twinkle Tray\Twinkle Tray.exe")),'')
  'Audio'=@("$env:windir\explorer.exe",'shell:AppsFolder\40459File-New-Project.EarTrumpet_725pr5jq8wr8a!EarTrumpet')
}
foreach($k in $apps.Keys){
    $n="ARC $k";$a=$apps[$k];$icon="$arc\Suite\$n.ico"
    if(!(Test-Path -LiteralPath $a[0])){Write-Warning "$n dependency was not found. Install it from the official source."}
    Shortcut "$links\$n.lnk" $a[0] $a[1] $icon
    Shortcut "$menu\$n.lnk" $a[0] $a[1] $icon
}
Shortcut "$menu\ARC Ecosystem.lnk" "$arc\Suite\Suite.exe" '' "$arc\Suite\ARC Desktop.ico"
Shortcut "$arc\Island\Control.lnk" "$arc\Island\ArcIsland.exe" '--center' "$arc\Reactor.ico"
if(!$NoStartup){
    Shortcut "$startup\ARC Island.lnk" "$arc\Island\ArcIsland.exe" '' "$arc\Reactor.ico"
    $taskName='ARC - Restaurar nombre y reactor tras actualizar'
    $action=New-ScheduledTaskAction -Execute "$arc\ArcIdentity.exe"
    $repeat=New-ScheduledTaskTrigger -Once -At (Get-Date) -RepetitionInterval (New-TimeSpan -Minutes 1)
    $logon=New-ScheduledTaskTrigger -AtLogOn -User (whoami)
    $options=New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable -MultipleInstances IgnoreNew
    Register-ScheduledTask -TaskName $taskName -Action $action -Trigger @($logon,$repeat) -Settings $options -User (whoami) -Force|Out-Null
    Start-ScheduledTask -TaskName $taskName
}
if(!$SkipSeelenTheme){
    $sl=Join-Path $roaming 'com.seelen.seelen-ui'
    $theme=Join-Path $sl 'themes\arc-liquid'
    $toolbar=Join-Path $sl 'data\seelen-fancy-toolbar\state.yml'
    $settings=Join-Path $sl 'settings.json'
    New-Item -ItemType Directory -Path $theme,(Split-Path $toolbar) -Force|Out-Null
    Copy-Item "$root\config\seelen\arc-liquid\*" $theme -Force
    if(Test-Path -LiteralPath $settings){Copy-New $settings "$settings.before-arc.bak"}
    $defaults=Get-Content "$root\config\seelen\settings.arc.json" -Raw|ConvertFrom-Json
    if(Test-Path -LiteralPath $settings){
        $config=Get-Content $settings -Raw|ConvertFrom-Json
        if(!$config.PSObject.Properties['activeThemes']){$config|Add-Member NoteProperty activeThemes @()}
        $config.activeThemes=@($config.activeThemes|Where-Object{$_})+@('@arc/liquid-glass')|Select-Object -Unique
        if(!$config.PSObject.Properties['byWidget']){$config|Add-Member NoteProperty byWidget $defaults.byWidget}
        else{foreach($p in $defaults.byWidget.PSObject.Properties){$config.byWidget|Add-Member NoteProperty $p.Name $p.Value -Force}}
    }else{$config=$defaults}
    $config|ConvertTo-Json -Depth 25|Set-Content -LiteralPath $settings -Encoding UTF8
    if(Test-Path -LiteralPath $toolbar){Copy-New $toolbar "$toolbar.before-arc.bak"}
    $yml=[IO.File]::ReadAllText("$root\config\seelen\toolbar.yml.template").Replace('__MUSIC_LINK_JS__',("$menu\ARC Music.lnk").Replace('\','\\\\')).Replace('__CONTROL_LINK_JS__',("$arc\Island\Control.lnk").Replace('\','\\'))
    [IO.File]::WriteAllText($toolbar,$yml,[Text.UTF8Encoding]::new($false))
    Write-Host 'Restart Seelen UI to apply ARC Liquid Glass.'
}
Write-Host 'ARC Ecosystem installed. Open it from Start; launch ARC Island after installation or sign in again.'
