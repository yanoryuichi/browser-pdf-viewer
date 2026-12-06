#Requires -Version 5.1
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repoRoot = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$project = Join-Path $repoRoot 'src\BrowserPdfViewer\BrowserPdfViewer.csproj'
$runtime = 'win-x64'
$publishDirectory = Join-Path $repoRoot "artifacts\publish\$runtime"
$exePath = Join-Path $publishDirectory 'BrowserPdfViewer.exe'
if (-not (Test-Path -LiteralPath $exePath -PathType Leaf)) {
    throw "Published executable not found: $exePath. Run scripts\publish.ps1 first."
}

Push-Location -LiteralPath $repoRoot
try {
    $versionOutput = & dotnet msbuild $project -nologo -getProperty:Version -p:Configuration=Release "-p:RuntimeIdentifier=$runtime"
    if ($LASTEXITCODE -ne 0) { throw "Could not read the project version (exit code $LASTEXITCODE)." }
}
finally {
    Pop-Location
}
$version = ($versionOutput -join [Environment]::NewLine).Trim()
if ($version -notmatch '\A\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?(?:\+[0-9A-Za-z.-]+)?\z') {
    throw "Unexpected project version: $version"
}

$exe = Get-Item -LiteralPath $exePath
$productVersion = $exe.VersionInfo.ProductVersion
$releaseVersion = ($version -split '\+', 2)[0]
if (-not $productVersion -or ($productVersion -split '\+', 2)[0] -cne $releaseVersion) {
    throw "Published EXE version '$productVersion' does not match project version '$version'. Run scripts\publish.ps1 again."
}

$manifestPath = "$publishDirectory.runtime-packs.json"
if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
    throw 'Publish metadata is missing. Run scripts\publish.ps1 again.'
}
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if ($manifest.Sha256 -cne (Get-FileHash -LiteralPath $exePath -Algorithm SHA256).Hash) {
    throw 'Publish metadata does not match the executable. Run scripts\publish.ps1 again.'
}
$corePacks = @($manifest.RuntimePacks | Where-Object { $_.FrameworkName -eq 'Microsoft.NETCore.App' })
$desktopPacks = @($manifest.RuntimePacks | Where-Object { $_.FrameworkName -eq 'Microsoft.WindowsDesktop.App' })
if ($corePacks.Count -ne 1 -or $desktopPacks.Count -ne 1) {
    throw 'Publish metadata must identify the .NET Runtime and Windows Desktop Runtime packs.'
}
$corePack = $corePacks[0]
$desktopPack = $desktopPacks[0]

$files = [ordered]@{
    'BrowserPdfViewer.exe' = $exePath
    'PdfFile.ico' = (Join-Path $repoRoot 'assets\PdfFile.ico')
    'register.ps1' = (Join-Path $PSScriptRoot 'register.ps1')
    'unregister.ps1' = (Join-Path $PSScriptRoot 'unregister.ps1')
    'association.ps1' = (Join-Path $PSScriptRoot 'association.ps1')
    'README.txt' = (Join-Path $repoRoot 'docs\distribution-readme.txt')
    'LICENSE' = (Join-Path $repoRoot 'LICENSE')
    'LICENSE-dotnet-runtime.txt' = (Join-Path $corePack.PackageDirectory 'LICENSE.TXT')
    'THIRD-PARTY-NOTICES-dotnet-runtime.txt' = (Join-Path $corePack.PackageDirectory 'THIRD-PARTY-NOTICES.TXT')
    'LICENSE-windows-desktop-runtime.txt' = (Join-Path $desktopPack.PackageDirectory 'LICENSE')
}
$desktopNotices = Join-Path $desktopPack.PackageDirectory 'THIRD-PARTY-NOTICES.TXT'
if (Test-Path -LiteralPath $desktopNotices -PathType Leaf) {
    $files['THIRD-PARTY-NOTICES-windows-desktop-runtime.txt'] = $desktopNotices
}
else {
    $noticeDirectory = Join-Path $repoRoot "licenses\windowsdesktop\$($desktopPack.NuGetPackageVersion)"
    foreach ($component in @('winforms', 'wpf')) {
        $name = "THIRD-PARTY-NOTICES-$component.txt"
        $files[$name] = Join-Path $noticeDirectory $name
    }
}
foreach ($source in $files.Values) {
    if (-not (Test-Path -LiteralPath $source -PathType Leaf) -or (Get-Item -LiteralPath $source).Length -eq 0) {
        throw "Required package file is missing or empty: $source"
    }
}

$packageName = "BrowserPdfViewer-$version-$runtime"
$dist = Join-Path $repoRoot 'artifacts\dist'
$packageDirectory = Join-Path $dist $packageName
$zipPath = Join-Path $dist "$packageName.zip"
if (Test-Path -LiteralPath $packageDirectory) {
    $directoryInfo = Get-Item -LiteralPath $packageDirectory -Force
    if ($directoryInfo -isnot [IO.DirectoryInfo] -or ($directoryInfo.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Package output must be a regular directory: $packageDirectory"
    }
    foreach ($item in (Get-ChildItem -LiteralPath $packageDirectory -Force)) {
        if ($item -isnot [IO.FileInfo] -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
            $item.Name -notin $files.Keys) {
            throw "Unexpected item in the package output directory: $($item.FullName)"
        }
    }
}
if (Test-Path -LiteralPath $zipPath) {
    $zipInfo = Get-Item -LiteralPath $zipPath -Force
    if ($zipInfo -isnot [IO.FileInfo] -or ($zipInfo.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Package ZIP output must be a regular file: $zipPath"
    }
}
[void][IO.Directory]::CreateDirectory($packageDirectory)

$packageFiles = foreach ($name in $files.Keys) {
    $destination = Join-Path $packageDirectory $name
    Copy-Item -LiteralPath $files[$name] -Destination $destination -Force
    $destination
}
$temporaryZip = Join-Path $dist "$([guid]::NewGuid().ToString('N')).zip"
try {
    Compress-Archive -LiteralPath $packageFiles -DestinationPath $temporaryZip
    Move-Item -LiteralPath $temporaryZip -Destination $zipPath -Force
}
finally {
    [IO.File]::Delete($temporaryZip)
}

Write-Output $packageDirectory, $zipPath
