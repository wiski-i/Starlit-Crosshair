# Generate the embedded title icon from the main artwork at build time.
# The editor only needs the small resource, even on machines with little RAM.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$folder = Join-Path $PSScriptRoot 'obj'
[IO.Directory]::CreateDirectory($folder) | Out-Null
$art = [Drawing.Image]::FromFile((Join-Path $PSScriptRoot 'assets\Crosshair.png'))
try {
    $size = 54
    $logo = [Drawing.Bitmap]::new($size, $size)
    try {
        $g = [Drawing.Graphics]::FromImage($logo)
        try {
            $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $g.DrawImage($art, [Drawing.Rectangle]::new(0, 0, $size, $size))
        }
        finally { $g.Dispose() }
        $logo.Save((Join-Path $folder 'Crosshair.Title.png'), [Drawing.Imaging.ImageFormat]::Png)
    }
    finally { $logo.Dispose() }
}
finally { $art.Dispose() }
