# Renders installer\app.ico from the same design as IconFactory (blue square,
# white "EN"), so the setup, the Start-menu shortcut and the tray icon match.
# Multi-size PNG-compressed ICO - Vista+ reads 256 px entries this way.

param(
    [string]$Out = (Join-Path (Split-Path -Parent $PSScriptRoot) 'installer\app.ico'),
    [int[]]$Sizes = @(16, 24, 32, 48, 64, 128, 256)
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$pngs = foreach ($size in $Sizes) {
    $bitmap = New-Object System.Drawing.Bitmap $size, $size
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
        $graphics.Clear([System.Drawing.Color]::Transparent)
        $brush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(37, 99, 235))
        try { $graphics.FillRectangle($brush, 0, 0, $size, $size) } finally { $brush.Dispose() }

        $font = New-Object System.Drawing.Font 'Segoe UI', ($size * 0.42), ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
        $white = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
        $format = New-Object System.Drawing.StringFormat
        try {
            $format.Alignment = [System.Drawing.StringAlignment]::Center
            $format.LineAlignment = [System.Drawing.StringAlignment]::Center
            $graphics.DrawString('EN', $font, $white, (New-Object System.Drawing.RectangleF 0, 0, $size, $size), $format)
        } finally {
            $format.Dispose(); $white.Dispose(); $font.Dispose()
        }

        $stream = New-Object System.IO.MemoryStream
        $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
        , $stream.ToArray()
    } finally {
        $graphics.Dispose(); $bitmap.Dispose()
    }
}

New-Item -ItemType Directory -Force (Split-Path -Parent $Out) | Out-Null
$file = [System.IO.File]::Create($Out)
$writer = New-Object System.IO.BinaryWriter $file
try {
    $writer.Write([uint16]0)                 # reserved
    $writer.Write([uint16]1)                 # type: icon
    $writer.Write([uint16]$Sizes.Count)

    $offset = 6 + 16 * $Sizes.Count
    for ($i = 0; $i -lt $Sizes.Count; $i++) {
        $size = $Sizes[$i]
        $data = $pngs[$i]
        $writer.Write([byte]($(if ($size -ge 256) { 0 } else { $size })))
        $writer.Write([byte]($(if ($size -ge 256) { 0 } else { $size })))
        $writer.Write([byte]0)               # palette
        $writer.Write([byte]0)               # reserved
        $writer.Write([uint16]1)             # color planes
        $writer.Write([uint16]32)            # bits per pixel
        $writer.Write([uint32]$data.Length)
        $writer.Write([uint32]$offset)
        $offset += $data.Length
    }

    foreach ($data in $pngs) { $writer.Write($data) }
} finally {
    $writer.Dispose(); $file.Dispose()
}

"Wrote $Out ($((Get-Item $Out).Length) bytes, $($Sizes.Count) sizes)"
