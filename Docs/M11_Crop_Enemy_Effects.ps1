Add-Type -AssemblyName System.Drawing

$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'Assets/_Project/Art/Enemies/Source'
$output = Join-Path $root 'Assets/_Project/Art/Enemies/Resources/EnemyCombatVisuals'
New-Item -ItemType Directory -Force -Path $output | Out-Null

$sheets = @(
    @{ File = 'EnemyRoster.png'; Names = @('skeleton','armored_orc','stone_golem','troll','dark_shaman','ogre_warlord') },
    @{ File = 'CombatEffects.png'; Names = @('Cannonball','Bomb','BallistaBolt','TeslaSpark','FrostBurst','FireImpact') }
)

foreach ($sheet in $sheets) {
    $bitmap = [System.Drawing.Bitmap]::new((Join-Path $source $sheet.File))
    try {
        $cellWidth = [int]($bitmap.Width / 3)
        $cellHeight = [int]($bitmap.Height / 2)
        for ($index = 0; $index -lt 6; $index++) {
            $originX = ($index % 3) * $cellWidth
            $originY = [int][Math]::Floor($index / 3) * $cellHeight
            $xMin = $bitmap.Width; $yMin = $bitmap.Height; $xMax = -1; $yMax = -1
            for ($y = $originY; $y -lt ($originY + $cellHeight); $y++) {
                for ($x = $originX; $x -lt ($originX + $cellWidth); $x++) {
                    if ($bitmap.GetPixel($x, $y).A -gt 24) {
                        if ($x -lt $xMin) { $xMin = $x }
                        if ($x -gt $xMax) { $xMax = $x }
                        if ($y -lt $yMin) { $yMin = $y }
                        if ($y -gt $yMax) { $yMax = $y }
                    }
                }
            }
            if ($xMax -lt 0) { throw "Empty cell $index in $($sheet.File)" }
            $bounds = [System.Drawing.Rectangle]::FromLTRB(
                [Math]::Max($originX, $xMin - 3), [Math]::Max($originY, $yMin - 3),
                [Math]::Min($originX + $cellWidth, $xMax + 4), [Math]::Min($originY + $cellHeight, $yMax + 4))
            $cut = [System.Drawing.Bitmap]::new(512, 512, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            try {
                $graphics = [System.Drawing.Graphics]::FromImage($cut)
                try {
                    $graphics.Clear([System.Drawing.Color]::Transparent)
                    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                    $scale = [Math]::Min(488.0 / $bounds.Width, 488.0 / $bounds.Height)
                    $width = [int][Math]::Round($bounds.Width * $scale)
                    $height = [int][Math]::Round($bounds.Height * $scale)
                    $target = [System.Drawing.Rectangle]::new([int]((512 - $width) / 2), 512 - $height - 12, $width, $height)
                    $graphics.DrawImage($bitmap, $target, $bounds, [System.Drawing.GraphicsUnit]::Pixel)
                } finally { $graphics.Dispose() }
                for ($py = 0; $py -lt 512; $py++) {
                    for ($px = 0; $px -lt 512; $px++) {
                        $pixel = $cut.GetPixel($px, $py)
                        $strayColor = $pixel.R -gt 235 -and $pixel.B -lt 50 -and
                            (($pixel.G -lt 35) -or ($pixel.G -gt 190 -and $pixel.G -lt 245))
                        if ($pixel.A -lt 24 -or ($sheet.File -eq 'EnemyRoster.png' -and $strayColor)) {
                            $cut.SetPixel($px, $py, [System.Drawing.Color]::Transparent)
                        }
                    }
                }
                $cut.Save((Join-Path $output ($sheet.Names[$index] + '.png')), [System.Drawing.Imaging.ImageFormat]::Png)
            } finally { $cut.Dispose() }
        }
    } finally { $bitmap.Dispose() }
}
