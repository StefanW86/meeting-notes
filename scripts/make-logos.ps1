<#
.SYNOPSIS
    Renders the Store logos in src/MeetingAssist.App/Assets from the geometry of logo.svg.
.DESCRIPTION
    No SVG rasterizer is installed on the build machine, so the shapes of logo.svg are drawn with GDI+.
    Keep both in step when the logo changes. The PNG files are committed; run this script only after a change.
.EXAMPLE
    powershell -File scripts/make-logos.ps1
.NOTES
    Author: Stefan <stefan.wendrich@gmail.com>
    Version: 1.0.0
#>
#Requires -Version 5.1
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$assets = Join-Path -Path (Split-Path -Path $PSScriptRoot -Parent) -ChildPath 'src\MeetingAssist.App\Assets'

function New-Logo {
    param([string]$Name, [int]$Width, [int]$Height)
    $bitmap = New-Object System.Drawing.Bitmap($Width, $Height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = 'AntiAlias'
    $graphics.Clear([System.Drawing.ColorTranslator]::FromHtml('#0F6CBD'))
    # The 100x100 drawing of logo.svg, centered; 80 percent of the shorter side.
    $scale = [Math]::Min($Width, $Height) * 0.8 / 100
    $graphics.TranslateTransform(($Width - 100 * $scale) / 2, ($Height - 100 * $scale) / 2)
    $graphics.ScaleTransform($scale, $scale)
    $white = [System.Drawing.Brushes]::White
    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, 5)
    $pen.StartCap = 'Round'
    $pen.EndCap = 'Round'
    $capsule = New-Object System.Drawing.Drawing2D.GraphicsPath
    $capsule.AddArc(40, 18, 20, 20, 180, 180)
    $capsule.AddArc(40, 36, 20, 20, 0, 180)
    $capsule.CloseFigure()
    $graphics.FillPath($white, $capsule)
    $graphics.DrawArc($pen, 31, 27, 38, 38, 0, 180)
    $graphics.DrawLine($pen, 50, 65, 50, 78)
    $graphics.DrawLine($pen, 40, 78, 60, 78)
    $bitmap.Save((Join-Path -Path $assets -ChildPath $Name), [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
}

New-Logo -Name 'StoreLogo.png' -Width 100 -Height 100
New-Logo -Name 'Square44x44Logo.scale-200.png' -Width 88 -Height 88
New-Logo -Name 'Square44x44Logo.targetsize-24_altform-unplated.png' -Width 24 -Height 24
New-Logo -Name 'Square71x71Logo.scale-200.png' -Width 142 -Height 142
New-Logo -Name 'Square150x150Logo.scale-200.png' -Width 300 -Height 300
New-Logo -Name 'Wide310x150Logo.scale-200.png' -Width 620 -Height 300
New-Logo -Name 'Square310x310Logo.scale-200.png' -Width 620 -Height 620
New-Logo -Name 'SplashScreen.scale-200.png' -Width 1240 -Height 600
