$appName = 'Browser PDF Viewer'
$progId = 'BrowserPdfViewer.PDF'
$progIdKey = "Software\Classes\$progId"
$capabilitiesKey = 'Software\BrowserPdfViewer\Capabilities'
$registeredAppsKey = 'Software\RegisteredApplications'
$openWithKey = 'Software\Classes\.pdf\OpenWithProgids'
$registrationMarker = 'BrowserPdfViewerRegistration'
$registrationOwner = 'd3cd59b2-f338-489b-9c5d-97c24db77bc7'
$currentUser = [Microsoft.Win32.Registry]::CurrentUser

function Invoke-WithPdfAssociationLock([scriptblock]$Action) {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    try { $name = "Global\BrowserPdfViewer.Association.$($identity.User.Value)" }
    finally { $identity.Dispose() }

    $mutex = [Threading.Mutex]::new($false, $name)
    $locked = $false
    try {
        try { $locked = $mutex.WaitOne([TimeSpan]::FromSeconds(15)) }
        catch [Threading.AbandonedMutexException] { $locked = $true }
        if (-not $locked) { throw 'Another Browser PDF Viewer association operation is still running. Try again after it finishes.' }
        & $Action
    }
    finally {
        if ($locked) { $mutex.ReleaseMutex() }
        $mutex.Dispose()
    }
}

function Get-PdfRegistryValue($Path, $Name) {
    $key = $currentUser.OpenSubKey($Path)
    if ($null -ne $key) {
        try {
            if ($key.GetValueNames() -contains $Name) {
                [pscustomobject]@{
                    Kind = $key.GetValueKind($Name)
                    Data = $key.GetValue($Name, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
                }
            }
        }
        finally { $key.Dispose() }
    }
}

function Test-PdfRegistryString($Entry, [string]$Value) {
    $null -ne $Entry -and $Entry.Kind -eq [Microsoft.Win32.RegistryValueKind]::String -and $Entry.Data -ceq $Value
}

function Test-PdfRegistryKey($Path) {
    $key = $currentUser.OpenSubKey($Path)
    if ($null -eq $key) { return $false }
    $key.Dispose()
    return $true
}

function Set-PdfRegistryValue($Path, $Name, $Value) {
    $key = $currentUser.CreateSubKey($Path)
    try { $key.SetValue($Name, $Value, [Microsoft.Win32.RegistryValueKind]::String) }
    finally { $key.Dispose() }
}

function Remove-PdfRegistryValue($Path, $Name) {
    $key = $currentUser.OpenSubKey($Path, $true)
    if ($null -ne $key) {
        try { $key.DeleteValue($Name, $false) }
        finally { $key.Dispose() }
    }
}

function Remove-PdfRegistryString($Path, $Name, [string]$ExpectedValue) {
    $entry = Get-PdfRegistryValue $Path $Name
    if ($null -ne $entry -and $entry.Kind -eq [Microsoft.Win32.RegistryValueKind]::String -and
        (-not $PSBoundParameters.ContainsKey('ExpectedValue') -or $entry.Data -ceq $ExpectedValue)) {
        Remove-PdfRegistryValue $Path $Name
    }
}

function Remove-EmptyPdfRegistryKey($Path) {
    $key = $currentUser.OpenSubKey($Path)
    if ($null -ne $key) {
        try { $empty = $key.ValueCount -eq 0 -and $key.SubKeyCount -eq 0 }
        finally { $key.Dispose() }
        if ($empty) { $currentUser.DeleteSubKey($Path, $false) }
    }
}

function Send-PdfAssociationChange {
    if (-not ('BrowserPdfViewer.Shell' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
namespace BrowserPdfViewer {
    public static class Shell {
        [DllImport("shell32.dll")]
        public static extern void SHChangeNotify(uint eventId, uint flags, IntPtr item1, IntPtr item2);
    }
}
'@
    }
    [BrowserPdfViewer.Shell]::SHChangeNotify(0x08000000, 0, [IntPtr]::Zero, [IntPtr]::Zero)
}
