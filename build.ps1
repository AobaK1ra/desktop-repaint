$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw "The .NET Framework C# compiler was not found at $csc"
}
& $csc /nologo /target:winexe /optimize+ /out:DesktopRepaint.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll .\DesktopRepaint.cs
if ($LASTEXITCODE -ne 0) {
    throw "C# compiler returned exit code $LASTEXITCODE"
}
