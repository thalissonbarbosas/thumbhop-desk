# Builds the files of a GitHub release in out\release: the program, SHA256SUMS and the notes from CHANGELOG.md.
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\build.ps1" | Out-Null
$version = [Reflection.AssemblyName]::GetAssemblyName("$PSScriptRoot\out\ThumbHopDesk.exe").Version.ToString(3)
$folder = "$PSScriptRoot\out\release\$version"
$name = "thumbhop-desk-$version.exe"
$utf8 = New-Object Text.UTF8Encoding $false
New-Item -ItemType Directory -Force $folder | Out-Null
Copy-Item "$PSScriptRoot\out\ThumbHopDesk.exe" "$folder\$name"
$hash = (Get-FileHash "$folder\$name" -Algorithm SHA256).Hash.ToLower()
[IO.File]::WriteAllText("$folder\SHA256SUMS", "$hash  $name`n", $utf8)

$notes = @()
$inside = $false
foreach ($line in [IO.File]::ReadAllLines("$PSScriptRoot\CHANGELOG.md")) {
    if ($line.StartsWith('## ')) { $inside = $line.StartsWith("## [$version]") }
    elseif ($inside) { $notes += $line }
}
if (-not $notes) { throw "CHANGELOG.md has no section for $version." }
$notes = ($notes -join "`n").Trim() + @"


### Install / verify

Needs Windows 11. Download ``$name``, put it in a folder of your own and open it. The program is not signed, so Windows may show a SmartScreen warning.

To check the download, run ``Get-FileHash $name`` in PowerShell and compare the result with ``SHA256SUMS``.

"@
[IO.File]::WriteAllText("$folder\notes.md", $notes.Replace("`r`n", "`n"), $utf8)
Get-ChildItem $folder
