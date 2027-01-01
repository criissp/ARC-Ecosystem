# Exercise real Windows version-resource rewriting on a synthetic unsigned program.
$dir=Join-Path ([IO.Path]::GetTempPath()) ("arc-brand-test-"+[Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $dir | Out-Null
$source=Join-Path $dir 'Stub.cs'
$exe=Join-Path $dir 'Rustify.exe'
@"
using System.Reflection;
[assembly:AssemblyProduct("Rustify")]
[assembly:AssemblyTitle("Rustify")]
[assembly:AssemblyVersion("9.8.7.0")]
[assembly:AssemblyFileVersion("9.8.7.0")]
[assembly:AssemblyInformationalVersion("9.8.7")]
class Stub { static void Main() {} }
"@ | Set-Content -LiteralPath $source -Encoding UTF8
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe "/out:$exe" $source
if($LASTEXITCODE -ne 0){throw 'Stub compilation failed'}
$before=(Get-Item -LiteralPath $exe).VersionInfo
$hash=(Get-FileHash -LiteralPath $exe).Hash
$args=@(('"'+"$root\assets\Reactor.ico"+'"'),('"'+$exe+'"'))
$p=Start-Process -FilePath "$root\dist\MusicBrand\MusicBrand.exe" -ArgumentList $args -PassThru -Wait -WindowStyle Hidden
$after=(Get-Item -LiteralPath $exe).VersionInfo
if($p.ExitCode -ne 0 -or $after.ProductName -ne 'ARC Music' -or $after.ProductVersion -ne $before.ProductVersion -or (Get-FileHash -LiteralPath "$exe.before-arc.bak").Hash -ne $hash){throw 'Identity branding test failed'}
$updated=(Get-FileHash -LiteralPath $exe).Hash
$p=Start-Process -FilePath "$root\dist\MusicBrand\MusicBrand.exe" -ArgumentList $args -PassThru -Wait -WindowStyle Hidden
if($p.ExitCode -ne 0 -or (Get-FileHash -LiteralPath $exe).Hash -ne $updated){throw 'Identity rewrite was not idempotent'}
foreach($f in @($source,$exe,"$exe.before-arc.bak")){Remove-Item -LiteralPath $f}
Remove-Item -LiteralPath $dir
Write-Host 'Identity branding verification passed.'
