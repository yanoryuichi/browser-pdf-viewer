#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$OutputDirectory,
    [string]$PackagesDirectory
)

$ErrorActionPreference = 'Stop'
$repoRoot = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$project = Join-Path $repoRoot 'src\BrowserPdfViewer\BrowserPdfViewer.csproj'
if (-not $OutputDirectory) {
    $OutputDirectory = Join-Path $repoRoot 'artifacts\publish\win-x64'
}
$outputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$publishArguments = @(
    'publish', $project, '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true',
    '-p:PublishSingleFile=true', '-p:PublishTrimmed=false',
    '-p:IncludeNativeLibrariesForSelfExtract=true', '-p:DebugType=embedded', '-o', $outputPath,
    '--nologo', '-v:q', '-clp:ErrorsOnly', '-getItem:ResolvedRuntimePack'
)
if ($PackagesDirectory) {
    $packagesPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($PackagesDirectory)
    $publishArguments += "-p:RestorePackagesPath=$packagesPath"
}

Push-Location -LiteralPath $repoRoot
try {
    $publishOutput = & dotnet @publishArguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed (exit code $LASTEXITCODE).$([Environment]::NewLine)$($publishOutput -join [Environment]::NewLine)"
    }
    $publishedExe = Join-Path $outputPath 'BrowserPdfViewer.exe'
    if (-not (Test-Path -LiteralPath $publishedExe -PathType Leaf)) {
        throw "Published executable was not found: $publishedExe"
    }
    # Record the packs resolved by this publish, rather than guessing from the installed SDK.
    $resolvedPacks = ($publishOutput -join [Environment]::NewLine | ConvertFrom-Json).Items.ResolvedRuntimePack
    $runtimePacks = foreach ($framework in @('Microsoft.NETCore.App', 'Microsoft.WindowsDesktop.App')) {
        $matchesForFramework = @($resolvedPacks | Where-Object { $_.FrameworkName -eq $framework })
        if ($matchesForFramework.Count -ne 1 -or -not $matchesForFramework[0].PackageDirectory -or
            -not $matchesForFramework[0].NuGetPackageVersion) {
            throw "Could not identify the runtime pack used for $framework."
        }
        $matchesForFramework[0] | Select-Object FrameworkName, NuGetPackageVersion, PackageDirectory
    }
    @{
        Sha256 = (Get-FileHash -LiteralPath $publishedExe -Algorithm SHA256).Hash
        RuntimePacks = @($runtimePacks)
    } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath "$outputPath.runtime-packs.json" -Encoding UTF8

    Write-Output $publishedExe
}
finally {
    Pop-Location
}
