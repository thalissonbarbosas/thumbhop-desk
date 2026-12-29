# Builds out\ThumbHopDesk.exe with the compiler that comes with Windows, after running the tests.
$ErrorActionPreference = 'Stop'
$framework = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$out = "$PSScriptRoot\out"
New-Item -ItemType Directory -Force $out | Out-Null

$common = @('/nologo', '/codepage:65001', '/platform:x64', '/optimize+', '/warn:4', "/lib:$framework,$framework\WPF",
    '/r:PresentationCore.dll', '/r:PresentationFramework.dll', '/r:WindowsBase.dll', '/r:System.Xaml.dll', '/r:Microsoft.CSharp.dll',
    '/r:System.Runtime.dll', '/r:System.Runtime.WindowsRuntime.dll', "/r:$env:WINDIR\System32\WinMetadata\Windows.Foundation.winmd", "/r:$env:WINDIR\System32\WinMetadata\Windows.ApplicationModel.winmd",
    "/win32manifest:$PSScriptRoot\res\app.manifest", "$PSScriptRoot\src\*.cs")

& "$framework\csc.exe" /target:exe /main:Tests "/out:$out\Tests.exe" $common "$PSScriptRoot\tests\Tests.cs"
if ($LASTEXITCODE) { throw 'The tests did not compile.' }
& "$out\Tests.exe"
if ($LASTEXITCODE) { throw 'The tests failed.' }
& "$out\Tests.exe" icon "$out\icon.ico"
& "$framework\csc.exe" /target:winexe /main:Program "/out:$out\ThumbHopDesk.exe" "/win32icon:$out\icon.ico" $common
if ($LASTEXITCODE) { throw 'The program did not compile.' }
Get-Item "$out\ThumbHopDesk.exe"