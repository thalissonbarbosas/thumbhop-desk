$ErrorActionPreference = 'Stop'
$out = "$PSScriptRoot\..\out" | Resolve-Path
$proof = "$out\proof"
New-Item -ItemType Directory -Force $proof | Out-Null
$package = Get-ChildItem "$out\store\*.msix" | Select-Object -Last 1
$signed = "$proof\signed.msix"
Copy-Item $package.FullName $signed -Force
[xml]$manifest = Get-Content -Raw -Encoding UTF8 "$out\msix\AppxManifest.xml"
$identity = $manifest.Package.Identity
$signtool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\signtool.exe" | Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1

$cert = New-SelfSignedCertificate -Type Custom -Subject $identity.Publisher -KeyUsage DigitalSignature -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddDays(1) `
    -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
try {
    Export-Certificate -Cert $cert -FilePath "$proof\test.cer" | Out-Null
    Import-Certificate "$proof\test.cer" -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null
    & $signtool.FullName sign /fd SHA256 /sha1 $cert.Thumbprint $signed
    if ($LASTEXITCODE) { throw 'signtool failed.' }

    Add-AppxPackage $signed
    $installed = Get-AppxPackage $identity.Name
    if ($installed.Version -ne $identity.Version) { throw "Installed version: $($installed.Version)" }
    "installed $($installed.PackageFullName)"

    Start-Process "shell:AppsFolder\$($installed.PackageFamilyName)!ThumbHopDesk"
    Start-Sleep 10
    $running = Get-Process ThumbHopDesk
    if (-not $running.Path.StartsWith($installed.InstallLocation)) { throw "Running from $($running.Path)" }
    "running from $($running.Path)"
    $running | Stop-Process

    $report = "$proof\packaged.txt"
    if (Test-Path $report) { Remove-Item $report }
    Invoke-CommandInDesktopPackage -PackageFamilyName $installed.PackageFamilyName -AppId ThumbHopDesk -Command "$out\Tests.exe" -Args "packaged `"$report`""
    $lines = @()
    for ($i = 0; $i -lt 30 -and $lines[-1] -notmatch 'passed$|failed$'; $i++) {
        Start-Sleep 1
        $lines = @(Get-Content $report -ErrorAction SilentlyContinue)
    }
    $lines
    if ($lines[-1] -ne 'all passed') { throw 'The checks inside the package failed.' }

    $appcert = "${env:ProgramFiles(x86)}\Windows Kits\10\App Certification Kit\appcert.exe"
    & $appcert reset
    & $appcert test -appxpackagepath $signed -reportoutputpath "$proof\wack.xml"
    [xml]$wack = Get-Content -Raw "$proof\wack.xml"
    $wack.SelectNodes('//TEST') | ForEach-Object { "$($_.RESULT.InnerText)  $($_.NAME)"; $_.SelectNodes('MESSAGES/MESSAGE') | ForEach-Object { "      $($_.TEXT)" } }
    "Windows App Certification Kit: $($wack.REPORT.OVERALL_RESULT)"
    if ($wack.REPORT.OVERALL_RESULT -eq 'FAIL') { throw 'The Windows App Certification Kit found a problem.' }
}
finally {
    Get-AppxPackage $identity.Name | Remove-AppxPackage
    Remove-Item "Cert:\LocalMachine\TrustedPeople\$($cert.Thumbprint)", "Cert:\CurrentUser\My\$($cert.Thumbprint)" -ErrorAction SilentlyContinue
}
