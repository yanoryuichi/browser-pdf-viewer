#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$ExecutablePath,
    [string]$IconPath
)

$ErrorActionPreference = 'Stop'
if ($PSBoundParameters.ContainsKey('ExecutablePath')) {
    if ([string]::IsNullOrWhiteSpace($ExecutablePath)) { throw 'ExecutablePath cannot be empty.' }
}
else {
    $ExecutablePath = Join-Path $PSScriptRoot 'BrowserPdfViewer.exe'
    if (-not (Test-Path -LiteralPath $ExecutablePath -PathType Leaf)) {
        $ExecutablePath = Join-Path $PSScriptRoot '..\artifacts\publish\win-x64\BrowserPdfViewer.exe'
    }
}
$executable = Get-Item -LiteralPath $ExecutablePath
if ($executable -isnot [IO.FileInfo] -or $executable.Name -ne 'BrowserPdfViewer.exe') {
    throw 'ExecutablePath must point to BrowserPdfViewer.exe.'
}

if (-not $IconPath) {
    $sidecarIcon = Join-Path $executable.DirectoryName 'PdfFile.ico'
    if (Test-Path -LiteralPath $sidecarIcon -PathType Leaf) { $IconPath = $sidecarIcon }
}
$associationIcon = '"{0}",0' -f $executable.FullName
if ($IconPath) {
    $icon = Get-Item -LiteralPath $IconPath
    if ($icon -isnot [IO.FileInfo] -or $icon.Extension -ne '.ico') {
        throw 'IconPath must point to an .ico file.'
    }
    $associationIcon = '"{0}",0' -f $icon.FullName
}

. (Join-Path $PSScriptRoot 'association.ps1')

Invoke-WithPdfAssociationLock {
    $ownsProgId = Test-PdfRegistryString (Get-PdfRegistryValue $progIdKey $registrationMarker) $registrationOwner
    $ownsCapabilities = Test-PdfRegistryString (Get-PdfRegistryValue $capabilitiesKey $registrationMarker) $registrationOwner
    if (((Test-PdfRegistryKey $progIdKey) -and -not $ownsProgId) -or
        ((Test-PdfRegistryKey $capabilitiesKey) -and -not $ownsCapabilities)) {
        throw 'A Browser PDF Viewer registry key already exists without the expected owner marker.'
    }

    $registeredPath = Get-PdfRegistryValue $registeredAppsKey $appName
    $openWithValue = Get-PdfRegistryValue $openWithKey $progId
    if (($null -ne $registeredPath -and
            (-not $ownsCapabilities -or -not (Test-PdfRegistryString $registeredPath $capabilitiesKey))) -or
        ($null -ne $openWithValue -and
            (-not $ownsProgId -or -not (Test-PdfRegistryString $openWithValue '')))) {
        throw 'A conflicting PDF application registration already exists.'
    }

    $entries = @(
        @{ Path = $progIdKey; Name = $registrationMarker; Data = $registrationOwner }
        @{ Path = $progIdKey; Name = ''; Data = 'Browser PDF Viewer PDF Document' }
        @{ Path = "$progIdKey\DefaultIcon"; Name = ''; Data = $associationIcon }
        @{ Path = "$progIdKey\shell\open\command"; Name = ''; Data = ('"{0}" "%1"' -f $executable.FullName) }
        @{ Path = $capabilitiesKey; Name = $registrationMarker; Data = $registrationOwner }
        @{ Path = $capabilitiesKey; Name = 'ApplicationName'; Data = $appName }
        @{ Path = $capabilitiesKey; Name = 'ApplicationDescription'; Data = 'View PDF files with Microsoft Edge or Google Chrome.' }
        @{ Path = $capabilitiesKey; Name = 'ApplicationIcon'; Data = ('"{0}",0' -f $executable.FullName) }
        @{ Path = "$capabilitiesKey\FileAssociations"; Name = '.pdf'; Data = $progId }
        @{ Path = $registeredAppsKey; Name = $appName; Data = $capabilitiesKey }
        @{ Path = $openWithKey; Name = $progId; Data = '' }
    )

    foreach ($entry in $entries) {
        $entry.Previous = Get-PdfRegistryValue $entry.Path $entry.Name
        if ($null -ne $entry.Previous -and $entry.Previous.Kind -ne [Microsoft.Win32.RegistryValueKind]::String) {
            throw "Unexpected registry value type at HKCU\$($entry.Path) [$($entry.Name)]."
        }
    }

    # Only prune private keys that were absent before this registration.
    $newPrivateKeys = @(
        "$progIdKey\shell\open\command", "$progIdKey\shell\open", "$progIdKey\shell",
        "$progIdKey\DefaultIcon", $progIdKey, "$capabilitiesKey\FileAssociations",
        $capabilitiesKey, 'Software\BrowserPdfViewer'
    ) | Where-Object { -not (Test-PdfRegistryKey $_) }

    $written = [System.Collections.Generic.Stack[hashtable]]::new()
    try {
        # Publish the shared entries after the ProgID and Capabilities are complete.
        foreach ($entry in $entries) {
            if (-not (Test-PdfRegistryString $entry.Previous $entry.Data)) {
                Set-PdfRegistryValue $entry.Path $entry.Name $entry.Data
                $written.Push($entry)
            }
        }
    }
    catch {
        foreach ($entry in $written) {
            try {
                if (Test-PdfRegistryString (Get-PdfRegistryValue $entry.Path $entry.Name) $entry.Data) {
                    if ($null -eq $entry.Previous) {
                        Remove-PdfRegistryValue $entry.Path $entry.Name
                    }
                    else {
                        Set-PdfRegistryValue $entry.Path $entry.Name $entry.Previous.Data
                    }
                }
            }
            catch { Write-Warning "Could not restore HKCU\$($entry.Path) [$($entry.Name)]: $_" }
        }
        foreach ($path in $newPrivateKeys) {
            try { Remove-EmptyPdfRegistryKey $path }
            catch { Write-Warning "Could not clean up HKCU\$path after registration failed: $_" }
        }
        throw
    }

    try { Send-PdfAssociationChange }
    catch { Write-Warning "The registration was saved, but Windows Explorer could not be notified: $_" }
    Write-Output 'Browser PDF Viewer is available in Windows Default apps settings.'
}
