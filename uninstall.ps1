$ErrorActionPreference = 'Stop'

$installDirectory = Join-Path $env:LOCALAPPDATA 'Programs\DesktopRepaint'
$installedExe = Join-Path $installDirectory 'DesktopRepaint.exe'
if (-not (Test-Path -LiteralPath $installedExe -PathType Leaf)) {
    Write-Output 'DesktopRepaint is not installed for this user.'
    exit 0
}

$disableStartup = Start-Process -FilePath $installedExe -ArgumentList '--disable-autostart' -PassThru -Wait -WindowStyle Hidden
if ($disableStartup.ExitCode -ne 0) {
    throw "Could not remove the sign-in startup shortcut (exit code $($disableStartup.ExitCode)). The application files were left in place."
}
& $installedExe --exit

$deadline = [DateTime]::UtcNow.AddSeconds(15)
do {
    $stillRunning = @(Get-Process -Name 'DesktopRepaint' -ErrorAction SilentlyContinue | Where-Object {
        try { $_.Path -eq $installedExe } catch { $false }
    })
    if ($stillRunning.Count -eq 0) { break }
    Start-Sleep -Milliseconds 250
} while ([DateTime]::UtcNow -lt $deadline)
if ($stillRunning.Count -gt 0) {
    throw 'DesktopRepaint is still running. Startup is disabled, but its files were left in place.'
}

Remove-Item -LiteralPath $installedExe -Force
if (@(Get-ChildItem -LiteralPath $installDirectory -Force).Count -eq 0) {
    Remove-Item -LiteralPath $installDirectory -Force
}
Write-Output 'DesktopRepaint was removed for this user.'
