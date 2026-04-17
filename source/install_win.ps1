[CmdletBinding()]
param(
    [ValidateSet("auto", "x64", "arm64")]
    [string]$Architecture = "auto",

    [string]$PackagePath,

    [string]$PackageRoot = (Join-Path $PSScriptRoot "artifacts\installer"),

    [string]$CertPath,

    [switch]$SkipCertImport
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
            throw "Unsupported Windows architecture: $([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture). Use -Architecture x64 or -Architecture arm64."
        }
    }
}

function Find-MsixPackage {
    param(
        [string]$Arch,
        [string]$PathHint,
        [string]$RootHint
    )

    if (-not [string]::IsNullOrWhiteSpace($PathHint)) {
        if (-not (Test-Path -LiteralPath $PathHint -PathType Leaf)) {
            throw "PackagePath not found: $PathHint"
        }
        return (Resolve-Path -LiteralPath $PathHint).Path
    }

    $searchRoots = @()
    if (-not [string]::IsNullOrWhiteSpace($RootHint)) {
        $searchRoots += $RootHint
    }
    $searchRoots += (Join-Path $PSScriptRoot "DEAPlanningStudio.MAUI\bin\Release\net9.0-windows10.0.19041.0\win-$Arch\AppPackages")

    $searchRoots = @($searchRoots | Where-Object { -not [string]::IsNullOrWhiteSpace($_) -and (Test-Path -LiteralPath $_ -PathType Container) } | Select-Object -Unique)
    if ($searchRoots.Count -eq 0) {
        throw "No valid package roots found. Build the installer first or pass -PackagePath."
    }

    foreach ($root in $searchRoots) {
        $match = Get-ChildItem -Path $root -Recurse -File -Filter "*_${Arch}.msix" |
            Where-Object { $_.FullName -notmatch "\\Dependencies\\" } |
            Sort-Object LastWriteTimeUtc -Descending |
            Select-Object -First 1
        if ($match) {
            return $match.FullName
        }
    }

    foreach ($root in $searchRoots) {
        $fallback = Get-ChildItem -Path $root -Recurse -File -Filter "*.msix" |
            Where-Object { $_.FullName -notmatch "\\Dependencies\\" } |
            Sort-Object LastWriteTimeUtc -Descending |
            Select-Object -First 1
        if ($fallback) {
            return $fallback.FullName
        }
    }

    throw "No MSIX package found in: $($searchRoots -join ', ')"
}

function Resolve-CertificatePath {
    param(
        [string]$MsixPath,
        [string]$CertHint
    )

    if (-not [string]::IsNullOrWhiteSpace($CertHint)) {
        if (-not (Test-Path -LiteralPath $CertHint -PathType Leaf)) {
            throw "CertPath not found: $CertHint"
        }
        return (Resolve-Path -LiteralPath $CertHint).Path
    }

    $packageDir = Split-Path -Path $MsixPath -Parent
    $candidate = Get-ChildItem -Path $packageDir -File -Filter "*.cer" |
        Sort-Object LastWriteTimeUtc -Descending |
        Select-Object -First 1

    if ($candidate) {
        return $candidate.FullName
    }

    return $null
}

$targetArch = Resolve-TargetArchitecture -Requested $Architecture
$msixPath = Find-MsixPackage -Arch $targetArch -PathHint $PackagePath -RootHint $PackageRoot
$msixDir = Split-Path -Path $msixPath -Parent
$resolvedCertPath = Resolve-CertificatePath -MsixPath $msixPath -CertHint $CertPath

Write-Host "[INFO] Target architecture: $targetArch"
Write-Host "[INFO] MSIX: $msixPath"

if (-not $SkipCertImport) {
    if ([string]::IsNullOrWhiteSpace($resolvedCertPath)) {
        throw "No .cer certificate found next to MSIX. Pass -CertPath or use -SkipCertImport if cert is already trusted."
    }

    Write-Host "[INFO] Importing certificate: $resolvedCertPath"
    Import-Certificate -FilePath $resolvedCertPath -CertStoreLocation "Cert:\CurrentUser\TrustedPeople" | Out-Null
    Import-Certificate -FilePath $resolvedCertPath -CertStoreLocation "Cert:\CurrentUser\Root" | Out-Null
}

$dependencyDir = Join-Path $msixDir "Dependencies\$targetArch"
if (Test-Path -LiteralPath $dependencyDir -PathType Container) {
    $deps = Get-ChildItem -Path $dependencyDir -File -Filter "*.msix" | Sort-Object Name
    foreach ($dep in $deps) {
        Write-Host "[INFO] Installing dependency: $($dep.FullName)"
        Add-AppxPackage -Path $dep.FullName -ErrorAction Stop
    }
}

Write-Host "[INFO] Installing app package..."
Add-AppxPackage -Path $msixPath -ForceUpdateFromAnyVersion -ErrorAction Stop
Write-Host "[SUCCESS] Installation complete."

