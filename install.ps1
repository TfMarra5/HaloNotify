# Run in Windows PowerShell 5.1 as the current user.
[CmdletBinding()]
param([switch]$TestNotification)
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -ne 'Desktop') {
    throw 'Run this script with Windows PowerShell (powershell.exe).'
}
$name = 'TfMarra5.HaloNotify'
if (!$TestNotification) {
    if (Get-Process HaloNotify -ErrorAction SilentlyContinue) {
        throw 'Choose Exit in the HaloNotify tray menu first.'
    }
    Push-Location $PSScriptRoot
    try {
        & "$PSScriptRoot\build.ps1"
        Add-AppxPackage -Register "$PSScriptRoot\bin\AppxManifest.xml"
    } finally { Pop-Location }
}
$package = Get-AppxPackage -Name $name
if (!$package) { throw 'Register HaloNotify first with .\install.ps1' }
$id = "$($package.PackageFamilyName)!Halo"
if (!$TestNotification) {
    Start-Process explorer.exe -ArgumentList "shell:AppsFolder\$id"
    Write-Host 'Select Connect notifications, then run .\install.ps1 -TestNotification'
    return
}

[Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType=WindowsRuntime] | Out-Null
[Windows.UI.Notifications.ToastNotification, Windows.UI.Notifications, ContentType=WindowsRuntime] | Out-Null
[Windows.Data.Xml.Dom.XmlDocument, Windows.Data.Xml.Dom.XmlDocument, ContentType=WindowsRuntime] | Out-Null
$sender = [Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($id)
if ($sender.Setting.ToString() -ne 'Enabled') { throw "Windows notifications: $($sender.Setting)" }
$stamp = Get-Date -Format 'HH:mm:ss'
$xml = New-Object Windows.Data.Xml.Dom.XmlDocument
$xml.LoadXml("<toast><visual><binding template='ToastGeneric'><text>HaloNotify test $stamp</text><text>Sent through Windows Notification Center.</text></binding></visual><audio silent='true'/></toast>")
$toast = [Windows.UI.Notifications.ToastNotification]::new($xml)
$toast.SuppressPopup = $true
$sender.Show($toast)
Write-Host "Submitted test $stamp. Check the top banner and Win+N to confirm delivery."
