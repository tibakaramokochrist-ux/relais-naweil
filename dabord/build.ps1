# Fabrique Dabord.exe avec le compilateur deja present dans Windows.
# -Tests <fichier.exe> fabrique aussi le programme de test.
# -Captures <fichier.exe> fabrique le programme qui photographie les ecrans.
param([string]$Tests, [string]$Captures, [string]$Sortie = "$PSScriptRoot\Dabord.exe", [switch]$SansApp)
$ErrorActionPreference = 'Stop'
$net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$meta = "$env:WINDIR\System32\WinMetadata"
$root = $PSScriptRoot
$icon = Join-Path $root 'Dabord.ico'
# L'application combinee Dabord + Relais porte le logo Relais (design/logo.svg).
if (Test-Path (Join-Path $root 'Dabord-Relais.ico')) { $icon = Join-Path $root 'Dabord-Relais.ico' }

if (-not (Test-Path $icon)) {
    # Une coche jaune neon sur un carre bleu electrique.
    Add-Type -AssemblyName System.Drawing
    $bmp = New-Object Drawing.Bitmap 256, 256
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $path = New-Object Drawing.Drawing2D.GraphicsPath
    foreach ($a in @(0, 0, 180), @(180, 0, 270), @(180, 180, 0), @(0, 180, 90)) { $path.AddArc($a[0], $a[1], 75, 75, $a[2], 90) }
    $path.CloseFigure()
    $fond = New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.Point 0, 0), (New-Object Drawing.Point 256, 256), ([Drawing.Color]::FromArgb(77, 124, 255)), ([Drawing.Color]::FromArgb(26, 47, 184))
    $g.FillPath($fond, $path)
    $pen = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(255, 238, 50)), 34
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'; $pen.LineJoin = 'Round'
    $g.DrawLines($pen, [Drawing.Point[]]@((New-Object Drawing.Point 66, 134), (New-Object Drawing.Point 112, 180), (New-Object Drawing.Point 192, 80)))
    $ms = New-Object IO.MemoryStream
    $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png)
    $png = $ms.ToArray()
    $w = New-Object IO.BinaryWriter ([IO.File]::Create($icon))
    $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]1)
    $w.Write([byte[]](0, 0, 0, 0)); $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$png.Length); $w.Write([uint32]22); $w.Write($png)
    $w.Close()
}

$refs = @('System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll', 'System.Xaml.dll', 'System.Web.Extensions.dll', 'System.Xml.dll', 'System.Xml.Linq.dll', 'System.IO.Compression.dll', 'Microsoft.CSharp.dll',
    'System.Runtime.dll', 'System.Runtime.InteropServices.WindowsRuntime.dll', 'System.Runtime.WindowsRuntime.dll', 'System.Threading.Tasks.dll',
    'WPF\WindowsBase.dll', 'WPF\PresentationCore.dll', 'WPF\PresentationFramework.dll', 'WPF\UIAutomationClient.dll', 'WPF\UIAutomationTypes.dll' | ForEach-Object { "/r:$net\$_" })
$refs += @('Windows.Foundation', 'Windows.Data', 'Windows.Globalization', 'Windows.Graphics', 'Windows.Media', 'Windows.Storage' | ForEach-Object { "/r:$meta\$_.winmd" })
$common = @('/nologo', '/optimize+', '/platform:x64', '/codepage:65001', '/utf8output', "/win32manifest:$root\app.manifest") + $refs
$src = Get-ChildItem "$root\src\*.cs" | ForEach-Object FullName

if (-not $SansApp) {
    & "$net\csc.exe" @common /target:winexe "/win32icon:$icon" "/out:$Sortie" @src
    if ($LASTEXITCODE) { exit 1 }
    "OK : $Sortie"
}
if ($Tests) {
    $coeur = 'Coeur.cs', 'Apprentissage.cs', 'Classe.cs', 'Lecteur.cs', 'Tableau.cs', 'Ocr.cs' | ForEach-Object { "$root\src\$_" }
    & "$net\csc.exe" @common /target:exe "/out:$Tests" @coeur "$root\tests\Tests.cs"
    if ($LASTEXITCODE) { exit 1 }
    "OK : $Tests"
}
if ($Captures) {
    & "$net\csc.exe" @common /target:exe /main:Dabord.Captures "/win32icon:$icon" "/out:$Captures" @src "$root\tests\Captures.cs"
    if ($LASTEXITCODE) { exit 1 }
    "OK : $Captures"
}
