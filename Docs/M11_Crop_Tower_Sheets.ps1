Add-Type -AssemblyName System.Drawing

$projectRoot = Split-Path $PSScriptRoot -Parent
$sourceRoot = Join-Path $projectRoot 'Assets/_Project/Art/Towers/Source'
$outputRoot = Join-Path $projectRoot 'Assets/_Project/Art/Towers/Resources/TowerVisuals'
New-Item -ItemType Directory -Force -Path $outputRoot | Out-Null

$sheets = @(
    @{ File='Base_Cannon_Bomb_Frost_Tesla.png'; Names=@('cannon','bomb','frost','tesla') },
    @{ File='Base_Ballista_Inferno_ArcherPaths.png'; Names=@('ballista','inferno','archer_A','archer_B') },
    @{ File='Cannon_Bomb_Paths.png'; Names=@('cannon_A','cannon_B','bomb_A','bomb_B') },
    @{ File='Frost_Tesla_Paths.png'; Names=@('frost_A','frost_B','tesla_A','tesla_B') },
    @{ File='Ballista_Inferno_Paths.png'; Names=@('ballista_A','ballista_B','inferno_A','inferno_B') },
    @{ File='Upgrade_Details.png'; Names=@('Reinforcement','Pennants','Crown','Plaque') }
)

foreach ($sheet in $sheets) {
    $bitmap = [System.Drawing.Bitmap]::new((Join-Path $sourceRoot $sheet.File))
    try {
        $halfWidth = [int][Math]::Floor($bitmap.Width / 2)
        $halfHeight = [int][Math]::Floor($bitmap.Height / 2)
        for ($index = 0; $index -lt 4; $index++) {
            $originX = ($index % 2) * $halfWidth
            $originY = [int][Math]::Floor($index / 2) * $halfHeight
            $xMin = $bitmap.Width; $yMin = $bitmap.Height; $xMax = 0; $yMax = 0
            for ($y = $originY; $y -lt ($originY + $halfHeight); $y++) {
                for ($x = $originX; $x -lt ($originX + $halfWidth); $x++) {
                    if ($bitmap.GetPixel($x, $y).A -gt 20) {
                        if ($x -lt $xMin) { $xMin = $x }
                        if ($x -gt $xMax) { $xMax = $x }
                        if ($y -lt $yMin) { $yMin = $y }
                        if ($y -gt $yMax) { $yMax = $y }
                    }
                }
            }
            if ($xMin -gt $xMax) { throw "Empty quadrant: $($sheet.File) $index" }
            $bounds = [System.Drawing.Rectangle]::new([Math]::Max($originX, $xMin - 4), [Math]::Max($originY, $yMin - 4),
                [Math]::Min($originX + $halfWidth, $xMax + 5) - [Math]::Max($originX, $xMin - 4),
                [Math]::Min($originY + $halfHeight, $yMax + 5) - [Math]::Max($originY, $yMin - 4))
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
                # Generated sheets can place the next cell's artwork just below a tower's base.
                # A transparent gap before the normal 12 px ground margin identifies that stray island.
                $firstGap = -1
                $laterOpaque = $false
                $seenOpaque = $false
                for ($y = 440; $y -lt 512; $y++) {
                    $rowOpaque = $false
                    for ($x = 0; $x -lt 512; $x++) {
                        if ($cut.GetPixel($x, $y).A -gt 20) { $rowOpaque = $true; break }
                    }
                    if ($rowOpaque) {
                        if ($firstGap -ge 0) { $laterOpaque = $true }
                        $seenOpaque = $true
                    } elseif ($seenOpaque -and $firstGap -lt 0) { $firstGap = $y }
                }
                if ($firstGap -ge 0 -and $firstGap -lt 490 -and $laterOpaque) {
                    for ($y = $firstGap; $y -lt 512; $y++) {
                        for ($x = 0; $x -lt 512; $x++) {
                            $cut.SetPixel($x, $y, [System.Drawing.Color]::Transparent)
                        }
                    }
                }
                $cut.Save((Join-Path $outputRoot ($sheet.Names[$index] + '.png')), [System.Drawing.Imaging.ImageFormat]::Png)
            } finally { $cut.Dispose() }
        }
    } finally { $bitmap.Dispose() }
}
