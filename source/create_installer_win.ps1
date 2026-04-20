[CmdletBinding()]
param(
    [ValidateSet("auto", "x64", "arm64")]
    [string]$Architecture = "auto",

    [ValidateSet("Release", "Debug")]
    [string]$Configuration = "Release",

    [string]$ProjectPath = (Join-Path $PSScriptRoot "DEAPlanningStudio.MAUI\DEAPlanningStudio.MAUI.csproj"),

    [string]$OutputRoot = (Join-Path $PSScriptRoot "artifacts\installer"),

    [string]$CertificateSubject,

    [switch]$SkipCertificateTrust
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Resolve-TargetArchitecture {
    param([string]$Requested)

    if ($Requested -ne "auto") {
        return $Requested
    }

    switch ([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture) {
        "Arm64" { return "arm64" }
        "X64" { return "x64" }
        default {
            throw "Unsupported OS architecture '$([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture)'. Pass -Architecture x64 or arm64."
        }
    }
}

function Resolve-SignToolPath {
    $cmd = Get-Command signtool.exe -ErrorAction SilentlyContinue
    if ($cmd) {
        return $cmd.Source
    }

    $candidates = @(
        "C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64\signtool.exe",
        "C:\Program Files (x86)\Windows Kits\10\bin\10.0.19041.0\x64\signtool.exe"
    )

    foreach ($candidate in $candidates) {
        if (Test-Path -LiteralPath $candidate -PathType Leaf) {
            return $candidate
        }
    }

    throw "signtool.exe not found. Install Windows SDK signing tools."
}

function Resolve-CertificateSubject {
    param(
        [string]$ProvidedSubject,
        [string]$RepoRoot
    )

    if (-not [string]::IsNullOrWhiteSpace($ProvidedSubject)) {
        return $ProvidedSubject
    }

    $manifestPath = Join-Path $RepoRoot "DEAPlanningStudio.MAUI\Platforms\Windows\Package.appxmanifest"
    if (Test-Path -LiteralPath $manifestPath -PathType Leaf) {
        try {
            [xml]$manifest = Get-Content -LiteralPath $manifestPath
            $publisher = $manifest.Package.Identity.Publisher
            if (-not [string]::IsNullOrWhiteSpace($publisher)) {
                return $publisher
            }
        }
        catch {
            # Fall back to default subject below.
        }
    }

    return "CN=User Name"
}

function Get-OrCreateCodeSigningCertificate {
    param([string]$Subject)

    $existing = Get-ChildItem Cert:\CurrentUser\My |
        Where-Object {
            $_.Subject -eq $Subject -and
            $_.HasPrivateKey -and
            $_.NotAfter -gt (Get-Date)
        } |
        Sort-Object NotBefore -Descending |
        Select-Object -First 1

    if ($existing) {
        return $existing
    }

    return New-SelfSignedCertificate `
        -Type CodeSigningCert `
        -Subject $Subject `
        -CertStoreLocation "Cert:\CurrentUser\My" `
        -NotAfter (Get-Date).AddYears(3)
}

function Find-LatestMsix {
    param(
        [string]$Root,
        [string]$Arch
    )

    if (-not (Test-Path -LiteralPath $Root -PathType Container)) {
        throw "Installer output folder not found: $Root"
    }

    $match = Get-ChildItem -Path $Root -Recurse -File -Filter "*_${Arch}.msix" |
        Where-Object { $_.FullName -notmatch "\\Dependencies\\" } |
        Sort-Object LastWriteTimeUtc -Descending |
        Select-Object -First 1

    if ($match) {
        return $match.FullName
    }

    $fallback = Get-ChildItem -Path $Root -Recurse -File -Filter "*.msix" |
        Where-Object { $_.FullName -notmatch "\\Dependencies\\" } |
        Sort-Object LastWriteTimeUtc -Descending |
        Select-Object -First 1

    if ($fallback) {
        return $fallback.FullName
    }

    throw "No MSIX found under: $Root"
}

$targetArch = Resolve-TargetArchitecture -Requested $Architecture
$rid = "win-$targetArch"
$signTool = Resolve-SignToolPath
$resolvedSubject = Resolve-CertificateSubject -ProvidedSubject $CertificateSubject -RepoRoot $PSScriptRoot

if (-not (Test-Path -LiteralPath $ProjectPath -PathType Leaf)) {
    throw "Project file not found: $ProjectPath"
}

New-Item -ItemType Directory -Path $OutputRoot -Force | Out-Null

Write-Host "[INFO] Target architecture: $targetArch"
Write-Host "[INFO] RuntimeIdentifier: $rid"
Write-Host "[INFO] Project: $ProjectPath"
Write-Host "[INFO] Output root: $OutputRoot"
Write-Host "[INFO] Certificate subject: $resolvedSubject"

dotnet publish $ProjectPath `
    -f net9.0-windows10.0.19041.0 `
    -c $Configuration `
    -p:RuntimeIdentifier=$rid `
    -p:WindowsPackageType=MSIX `
    -p:GenerateAppxPackageOnBuild=true `
    -p:AppxPackageSigningEnabled=false `
    -p:AppxPackageDir="$OutputRoot\" `
    -m:1 `
    -v:minimal

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

$msixPath = Find-LatestMsix -Root $OutputRoot -Arch $targetArch
$msixDir = Split-Path -Path $msixPath -Parent

$cert = Get-OrCreateCodeSigningCertificate -Subject $resolvedSubject
$thumbprint = $cert.Thumbprint

Write-Host "[INFO] Signing MSIX with cert: $($cert.Subject)"
Write-Host "[INFO] Thumbprint: $thumbprint"
& $signTool sign /fd SHA256 /sha1 $thumbprint /s My "$msixPath"

$cerPath = Join-Path $msixDir "DEAPlanningStudio.SelfSigned.cer"
Export-Certificate -Cert $cert -FilePath $cerPath | Out-Null

if (-not $SkipCertificateTrust) {
    Import-Certificate -FilePath $cerPath -CertStoreLocation "Cert:\CurrentUser\TrustedPeople" | Out-Null
    Import-Certificate -FilePath $cerPath -CertStoreLocation "Cert:\CurrentUser\Root" | Out-Null
}

Write-Host "[SUCCESS] Installer created: $msixPath"
Write-Host "[SUCCESS] Certificate exported: $cerPath"
if (-not $SkipCertificateTrust) {
    Write-Host "[SUCCESS] Certificate imported to CurrentUser TrustedPeople and Root."
}

