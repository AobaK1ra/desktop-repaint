param([string] $Version = '1.0.0')
$ErrorActionPreference = 'Stop'
$version = $Version
$archiveName = "DesktopRepaint-v$version-Windows.zip"
$outputDirectory = Join-Path $PSScriptRoot 'dist'
$stagingDirectory = Join-Path $env:TEMP ('DesktopRepaint-package-' + [Guid]::NewGuid().ToString('N'))

$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw "The .NET Framework C# compiler was not found at $compiler"
}
New-Item -ItemType Directory -Path $stagingDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
try {
    $stagedExe = Join-Path $stagingDirectory 'DesktopRepaint.exe'
    & $compiler /nologo /target:winexe /optimize+ "/out:$stagedExe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll (Join-Path $PSScriptRoot 'DesktopRepaint.cs')
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $stagedExe -PathType Leaf)) {
        throw "C# compiler failed to produce DesktopRepaint.exe (exit code $LASTEXITCODE)."
    }
    foreach ($file in @('install.ps1', 'uninstall.ps1', 'README.md', 'LICENSE')) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $stagingDirectory
    }
    $archivePath = Join-Path $outputDirectory $archiveName
    if (Test-Path -LiteralPath $archivePath) { Remove-Item -LiteralPath $archivePath -Force }
    Compress-Archive -Path (Join-Path $stagingDirectory '*') -DestinationPath $archivePath -CompressionLevel Optimal
    Write-Output $archivePath
}
finally {
    if ((Split-Path -Parent $stagingDirectory) -eq $env:TEMP -and (Test-Path -LiteralPath $stagingDirectory)) {
        Remove-Item -LiteralPath $stagingDirectory -Recurse -Force
    }
}
