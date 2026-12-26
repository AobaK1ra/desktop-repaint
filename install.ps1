$ErrorActionPreference = 'Stop'

$packageExe = Join-Path $PSScriptRoot 'DesktopRepaint.exe'
if (-not (Test-Path -LiteralPath $packageExe -PathType Leaf)) {
    throw "DesktopRepaint.exe was not found beside this script. Extract the full release ZIP first."
}

$installDirectory = Join-Path $env:LOCALAPPDATA 'Programs\DesktopRepaint'
$installedExe = Join-Path $installDirectory 'DesktopRepaint.exe'

if (Test-Path -LiteralPath $installedExe -PathType Leaf) {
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
        throw 'The current DesktopRepaint process did not stop in time. No files were replaced.'
    }
}

New-Item -ItemType Directory -Path $installDirectory -Force | Out-Null
Copy-Item -LiteralPath $packageExe -Destination $installedExe -Force

$enableStartup = Start-Process -FilePath $installedExe -ArgumentList '--enable-autostart' -PassThru -Wait -WindowStyle Hidden
if ($enableStartup.ExitCode -ne 0) {
    throw "Could not enable sign-in startup (exit code $($enableStartup.ExitCode)). The files were installed at $installDirectory."
}

Start-Process -FilePath $installedExe -WindowStyle Hidden
Write-Output "Installed to $installDirectory"
Write-Output 'Sign-in startup is enabled. The app runs in the system tray and its launcher restarts the worker after an unexpected exit.'
