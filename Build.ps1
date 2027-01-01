param([string]$Output = (Join-Path $PSScriptRoot 'dist'))
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw '64-bit Windows with .NET Framework 4.8 is required.' }
function Build-Exe($name,$sources,$refs,$icon,$target,$main=$null) {
    $args = @('/nologo','/optimize+','/target:winexe','/platform:x64',"/out:$target")
    if($main){$args += "/main:$main"}
    foreach($ref in $refs){$args += "/reference:$ref"}
    if($icon){$args += "/win32icon:$icon"}
    & $csc @args @sources
    if($LASTEXITCODE -ne 0){throw "Compilation failed: $name"}
}
@('Suite','Island','MusicBrand','Identity') | ForEach-Object {New-Item -ItemType Directory -Path (Join-Path $Output $_) -Force | Out-Null}
$common=@('System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Web.Extensions.dll')
$refs=@($common | ForEach-Object {Join-Path $framework $_})
$ambience=Join-Path $root 'src\Island\Ambience.cs'
$suite=@(Get-ChildItem "$root\src\Suite" -Filter *.cs | Select-Object -ExpandProperty FullName)+@($ambience)
Build-Exe 'ARC Ecosystem' $suite $refs "$root\assets\Suite\ARC Desktop.ico" "$Output\Suite\Suite.exe"
$islandRefs=$refs+@('System.Runtime.dll','System.Runtime.WindowsRuntime.dll','System.Runtime.InteropServices.WindowsRuntime.dll','System.Xaml.dll'|ForEach-Object{Join-Path $framework $_})+@('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll'|ForEach-Object{Join-Path "$framework\WPF" $_})+@('Windows.Foundation.winmd','Windows.Media.winmd','Windows.Storage.winmd','Windows.Devices.winmd'|ForEach-Object{Join-Path "$env:windir\System32\WinMetadata" $_})
$island=@(Get-ChildItem "$root\src\Island" -Filter *.cs|Select-Object -ExpandProperty FullName)
Build-Exe 'ARC Island' $island $islandRefs "$root\assets\Reactor.ico" "$Output\Island\ArcIsland.exe"
Build-Exe 'ARC Music branding utility' @("$root\src\MusicBrand\MusicBrand.cs") $refs $null "$Output\MusicBrand\MusicBrand.exe"
Build-Exe 'ARC Identity' @("$root\src\Identity\ArcIdentity.cs","$root\src\MusicBrand\MusicBrand.cs") ($refs+@((Join-Path $framework 'Microsoft.CSharp.dll'))) "$root\assets\Reactor.ico" "$Output\Identity\ArcIdentity.exe" 'ArcIdentity'
Copy-Item "$root\assets\Suite\*" "$Output\Suite" -Force
Copy-Item "$root\assets\Island\*" "$Output\Island" -Force
Copy-Item "$root\src\Island\*.xaml" "$Output\Island" -Force
Write-Host "ARC Ecosystem build: $Output"
