param(
    [Parameter(Mandatory)][string]$Name,
    [Parameter(Mandatory)][string]$Publisher,
    [Parameter(Mandatory)][string]$PublisherDisplayName,
    [string]$DisplayName = 'ThumbHop Desk'
)
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\build.ps1" | Out-Host
$out = "$PSScriptRoot\out"
$layout = "$out\msix"
if (Test-Path $layout) { Remove-Item -Recurse $layout }
New-Item -ItemType Directory "$layout\Assets" | Out-Null
Copy-Item "$out\ThumbHopDesk.exe" $layout
& "$out\Tests.exe" assets "$layout\Assets"
if ($LASTEXITCODE) { throw 'The images were not written.' }

$version = [Reflection.AssemblyName]::GetAssemblyName("$out\ThumbHopDesk.exe").Version
[xml]$manifest = Get-Content -Raw -Encoding UTF8 "$PSScriptRoot\res\AppxManifest.xml"
$package = $manifest.Package
$package.Identity.SetAttribute('Name', $Name)
$package.Identity.SetAttribute('Publisher', $Publisher)
$package.Identity.SetAttribute('Version', $version.ToString(4))
$package.Properties.DisplayName = $DisplayName
$package.Properties.PublisherDisplayName = $PublisherDisplayName
$package.Applications.Application.VisualElements.SetAttribute('DisplayName', $DisplayName)
$package.Applications.Application.Extensions.Extension.StartupTask.SetAttribute('DisplayName', $DisplayName)
$manifest.Save("$layout\AppxManifest.xml")

$kit = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" | Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1
if (-not $kit) { throw 'makeappx.exe comes with the Windows SDK, which is not installed.' }
& "$($kit.DirectoryName)\makepri.exe" createconfig /cf "$out\priconfig.xml" /dq en-US /o | Out-Host
if ($LASTEXITCODE) { throw 'makepri createconfig failed.' }
[xml]$config = Get-Content -Raw "$out\priconfig.xml"
$split = $config.SelectSingleNode('/resources/packaging')
if ($split) { [void]$split.ParentNode.RemoveChild($split) }
$config.Save("$out\priconfig.xml")
& "$($kit.DirectoryName)\makepri.exe" new /pr $layout /cf "$out\priconfig.xml" /mn "$layout\AppxManifest.xml" /of "$layout\resources.pri" /o | Out-Host
if ($LASTEXITCODE) { throw 'makepri new failed.' }

$file = "$out\store\thumbhop-desk-$($version.ToString(3)).msix"
New-Item -ItemType Directory -Force "$out\store" | Out-Null
& $kit.FullName pack /d $layout /p $file /o | Out-Host
if ($LASTEXITCODE) { throw 'makeappx pack failed.' }
Get-Item $file
