# فتح إعدادات Smart App Control في Windows
$uris = @(
    "windowsdefender://smartappcontrol",
    "ms-settings:windowsdefender",
    "ms-settings:privacy-security"
)
foreach ($u in $uris) {
    try {
        Start-Process $u
        Write-Host "Opened: $u"
        break
    } catch {
        Write-Host "Could not open $u"
    }
}
