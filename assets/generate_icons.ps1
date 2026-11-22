Add-Type -AssemblyName System.Drawing

$assetsDir = "C:\Users\ritik\Tools\ModeSwitch\assets"

function Save-SolidIcon($filePath, $color) {
    $bmp = New-Object System.Drawing.Bitmap 32, 32
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::Transparent)

    $brush = New-Object System.Drawing.SolidBrush $color
    $g.FillEllipse($brush, 2, 2, 28, 28)

    # Inner ring
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), 2
    $g.DrawEllipse($pen, 5, 5, 22, 22)

    $hIcon = $bmp.GetHicon()
    $icon = [System.Drawing.Icon]::FromHandle($hIcon)

    $fs = New-Object System.IO.FileStream $filePath, ([System.IO.FileMode]::Create)
    $icon.Save($fs)
    $fs.Close()

    $pen.Dispose()
    $brush.Dispose()
    $g.Dispose()
    $bmp.Dispose()
}

Save-SolidIcon (Join-Path $assetsDir "everyday.ico") ([System.Drawing.Color]::FromArgb(46, 125, 50))
Save-SolidIcon (Join-Path $assetsDir "gaming.ico") ([System.Drawing.Color]::FromArgb(211, 47, 47))
Save-SolidIcon (Join-Path $assetsDir "development.ico") ([System.Drawing.Color]::FromArgb(25, 118, 210))

Write-Host "Icons generated cleanly."
