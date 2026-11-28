$ErrorActionPreference = "Stop"
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$outExe = Join-Path $dir "AimTrace.exe"
$icoPath = Join-Path $dir "aimtrace.ico"

# Generate crisp .ico file using System.Drawing so the EXE itself has a sleek crosshair icon
Add-Type -AssemblyName System.Drawing
$size = 64
$bmp = New-Object System.Drawing.Bitmap($size, $size)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)

$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$r = 14
$d = $r * 2
$rect = New-Object System.Drawing.Rectangle(3, 3, ($size - 6), ($size - 6))
$path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
$path.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
$path.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
$path.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
$path.CloseFigure()

$br = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, [System.Drawing.Color]::FromArgb(15, 32, 48), [System.Drawing.Color]::FromArgb(10, 18, 30), 45)
$penBorder = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(34, 211, 238), 2.5)
$g.FillPath($br, $path)
$g.DrawPath($penBorder, $path)

$penTrace = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(16, 185, 129), 4.2)
$penTrace.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$penTrace.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawBezier($penTrace, 12, 50, 20, 40, 26, 36, 32, 32)

$penRing = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(34, 211, 238), 3.0)
$g.DrawEllipse($penRing, 15, 15, 34, 34)
$g.DrawLine($penRing, 32, 9, 32, 20)
$g.DrawLine($penRing, 32, 44, 32, 55)
$g.DrawLine($penRing, 9, 32, 20, 32)
$g.DrawLine($penRing, 44, 32, 55, 32)

$dotBr = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(245, 158, 11))
$g.FillEllipse($dotBr, 27, 27, 10, 10)
$g.Dispose()

# Save as PNG-in-ICO (valid Vista+ Windows ICO format!)
$msPng = New-Object System.IO.MemoryStream
$bmp.Save($msPng, [System.Drawing.Imaging.ImageFormat]::Png)
$pngBytes = $msPng.ToArray()
$bmp.Dispose()
$msPng.Dispose()

$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0) # reserved
$bw.Write([UInt16]1) # type = ICO
$bw.Write([UInt16]1) # count = 1
$bw.Write([Byte]$size) # width
$bw.Write([Byte]$size) # height
$bw.Write([Byte]0)     # colors
$bw.Write([Byte]0)     # reserved
$bw.Write([UInt16]1)   # planes
$bw.Write([UInt16]32)  # bpp
$bw.Write([UInt32]$pngBytes.Length)
$bw.Write([UInt32]22)  # offset
$bw.Write($pngBytes)
$bw.Dispose()
$fs.Dispose()

# Compile C# sources into standalone WinExe with embedded HTML template and icon
$args = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/win32icon:$icoPath",
    "/out:$outExe",
    "/resource:$(Join-Path $dir 'ReportTemplate.html'),AimTrace.Report",
    "/reference:System.dll",
    "/reference:System.Core.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Windows.Forms.dll",
    "/reference:System.Web.Extensions.dll",
    (Join-Path $dir "Native.cs"),
    (Join-Path $dir "SensitivityConfig.cs"),
    (Join-Path $dir "RoundComparison.cs"),
    (Join-Path $dir "Storage.cs"),
    (Join-Path $dir "TraceAnalysis.cs"),
    (Join-Path $dir "ModernControls.cs"),
    (Join-Path $dir "RecorderWindow.cs"),
    (Join-Path $dir "Program.cs")
)

& $csc @args
if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE" }
Write-Host "Build succeeded:" $outExe "($( (Get-Item $outExe).Length ) bytes)"
