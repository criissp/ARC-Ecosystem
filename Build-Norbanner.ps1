param([string]$Destination=(Join-Path $PSScriptRoot 'dist\Norbanner'))
$ErrorActionPreference='Stop'
$patchDir=Join-Path $PSScriptRoot 'third-party\Norbanner'
$src=Join-Path $PSScriptRoot '.build\norbanner-v0.2.45'
if(!(Get-Command git -ErrorAction SilentlyContinue) -or !(Get-Command cargo -ErrorAction SilentlyContinue)){throw 'Git, Rust/MSVC and Visual Studio C++ Build Tools required.'}
if(Test-Path -LiteralPath $src){throw 'Build directory already exists. Use a clean checkout or remove only that build directory after reviewing it.'}
New-Item -ItemType Directory -Path (Split-Path $src) -Force|Out-Null
& git clone --depth 1 --branch v0.2.45 https://github.com/NobodyNot543/Norbanner.git $src
if($LASTEXITCODE -ne 0){throw 'Clone failed'}
Push-Location $src
try{
    & git apply --check "$patchDir\norbanner-v0.2.45-arc.patch"
    if($LASTEXITCODE -ne 0){throw 'Patch check failed'}
    & git apply "$patchDir\norbanner-v0.2.45-arc.patch"
    if($LASTEXITCODE -ne 0){throw 'Patch failed'}
    Copy-Item "$patchDir\assets\norbanner.ico" 'assets\brand\norbanner.ico' -Force
    Copy-Item "$patchDir\assets\norbanner-1024.png" 'assets\brand\norbanner-1024.png' -Force
    & cargo build --locked --release -p norbanner
    if($LASTEXITCODE -ne 0){throw 'Norbanner build failed'}
    New-Item -ItemType Directory -Path $Destination -Force|Out-Null
    Copy-Item 'target\release\norbanner.exe' $Destination -Force
}finally{Pop-Location}
