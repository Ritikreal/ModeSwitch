Add-Type -AssemblyName System.Drawing

$assetsDir = $PSScriptRoot

function Save-SolidIcon($filePath, $color) {
    $bmp = New-Object System.Drawing.Bitmap 32, 32
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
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

    $icon.Dispose()
    $pen.Dispose()
    $brush.Dispose()
    $g.Dispose()
    $bmp.Dispose()
}

Save-SolidIcon (Join-Path $assetsDir 'everyday.ico') ([System.Drawing.Color]::FromArgb(16, 185, 129))
Save-SolidIcon (Join-Path $assetsDir 'gaming.ico') ([System.Drawing.Color]::FromArgb(220, 68, 68))
Save-SolidIcon (Join-Path $assetsDir 'development.ico') ([System.Drawing.Color]::FromArgb(59, 130, 246))
Save-SolidIcon (Join-Path $assetsDir 'custom.ico') ([System.Drawing.Color]::FromArgb(20, 184, 166))

Write-Host "Icons generated cleanly in $assetsDir."
