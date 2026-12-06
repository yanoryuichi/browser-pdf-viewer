#Requires -Version 5.1
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'association.ps1')

Invoke-WithPdfAssociationLock {
    $ownsProgId = Test-PdfRegistryString (Get-PdfRegistryValue $progIdKey $registrationMarker) $registrationOwner
    $ownsCapabilities = Test-PdfRegistryString (Get-PdfRegistryValue $capabilitiesKey $registrationMarker) $registrationOwner
    if (-not ($ownsProgId -or $ownsCapabilities)) {
        Write-Output 'No owned Browser PDF Viewer registration was found.'
        return
    }

    Write-Warning 'If Browser PDF Viewer is the default for .pdf, select another default in Windows Settings before unregistering.'

    if ($ownsCapabilities) {
        Remove-PdfRegistryString $registeredAppsKey $appName $capabilitiesKey
        Remove-PdfRegistryString "$capabilitiesKey\FileAssociations" '.pdf' $progId
        Remove-PdfRegistryString $capabilitiesKey 'ApplicationName' $appName
        Remove-PdfRegistryString $capabilitiesKey 'ApplicationDescription' 'View PDF files with Microsoft Edge or Google Chrome.'
        Remove-PdfRegistryString $capabilitiesKey 'ApplicationIcon'
        Remove-EmptyPdfRegistryKey "$capabilitiesKey\FileAssociations"
        Remove-PdfRegistryString $capabilitiesKey $registrationMarker $registrationOwner
        Remove-EmptyPdfRegistryKey $capabilitiesKey
        Remove-EmptyPdfRegistryKey 'Software\BrowserPdfViewer'
    }

    if ($ownsProgId) {
        Remove-PdfRegistryString $openWithKey $progId ''
        Remove-PdfRegistryString "$progIdKey\shell\open\command" ''
        Remove-PdfRegistryString "$progIdKey\DefaultIcon" ''
        Remove-PdfRegistryString $progIdKey '' 'Browser PDF Viewer PDF Document'
        foreach ($suffix in @('\shell\open\command', '\shell\open', '\shell', '\DefaultIcon')) {
            Remove-EmptyPdfRegistryKey "$progIdKey$suffix"
        }
        Remove-PdfRegistryString $progIdKey $registrationMarker $registrationOwner
        Remove-EmptyPdfRegistryKey $progIdKey
    }

    try { Send-PdfAssociationChange }
    catch { Write-Warning "The registration was removed, but Windows Explorer could not be notified: $_" }
    Write-Output 'Browser PDF Viewer registration has been removed.'
}
