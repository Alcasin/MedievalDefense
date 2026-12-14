Add-Type -AssemblyName System.Drawing

$projectRoot = Split-Path $PSScriptRoot -Parent
$assetRoot = Join-Path $projectRoot 'Assets/_Project/Art/Towers/Resources/TowerVisuals'
$archerRoot = Join-Path $projectRoot 'Assets/_Project/Art/Prototype/Resources/M11Prototype/ArcherTower.png'
$families = @('archer','cannon','bomb','frost','tesla','ballista','inferno')
$columns = @('L1','L2','L3','L4A','L4B','L5A','L5B')
$sheet = [System.Drawing.Bitmap]::new(1770, 1880)
$graphics = [System.Drawing.Graphics]::FromImage($sheet)
$font = [System.Drawing.Font]::new('Arial', 16, [System.Drawing.FontStyle]::Bold)
$small = [System.Drawing.Font]::new('Arial', 13)
try {
    $graphics.Clear([System.Drawing.Color]::FromArgb(255, 25, 39, 38))
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.DrawString('MEDIEVAL DEFENSE  |  TOWER VISUAL PROGRESSION', $font,
        [System.Drawing.Brushes]::White, 30, 18)
    for ($column = 0; $column -lt 7; $column++) {
        $graphics.DrawString($columns[$column], $font, [System.Drawing.Brushes]::Khaki,
            [single](142 + 230 * $column), [single]55)
    }
    for ($row = 0; $row -lt 7; $row++) {
        $family = $families[$row]
        $y = 90 + 252 * $row
        $graphics.DrawString($family.ToUpperInvariant(), $small, [System.Drawing.Brushes]::White,
            [single]8, [single]($y + 95))
        for ($column = 0; $column -lt 7; $column++) {
            $x = 120 + 230 * $column
            $back = if ($column % 2 -eq 0) { [System.Drawing.Color]::FromArgb(255, 38, 60, 52) }
                else { [System.Drawing.Color]::FromArgb(255, 44, 67, 58) }
            $brush = [System.Drawing.SolidBrush]::new($back)
            try { $graphics.FillRectangle($brush, $x, $y, 224, 235) } finally { $brush.Dispose() }
            $name = if ($column -lt 3) { $family } elseif ($column % 2 -eq 1) { $family + '_A' }
                else { $family + '_B' }
            $path = if ($name -eq 'archer') { $archerRoot } else { Join-Path $assetRoot ($name + '.png') }
            $sprite = [System.Drawing.Bitmap]::new($path)
            try { $graphics.DrawImage($sprite, $x + 14, $y + 5, 196, 196) } finally { $sprite.Dispose() }
            if ($column -ge 1) {
                $detail = [System.Drawing.Bitmap]::new((Join-Path $assetRoot 'Reinforcement.png'))
                try { $graphics.DrawImage($detail, $x + 82, $y + 143, 60, 60) } finally { $detail.Dispose() }
            }
            if ($column -ge 2) {
                $detail = [System.Drawing.Bitmap]::new((Join-Path $assetRoot 'Pennants.png'))
                try { $graphics.DrawImage($detail, $x + 145, $y + 90, 62, 62) } finally { $detail.Dispose() }
            }
            if ($column -ge 5) {
                $detail = [System.Drawing.Bitmap]::new((Join-Path $assetRoot 'Crown.png'))
                try { $graphics.DrawImage($detail, $x + 80, $y + 8, 70, 50) } finally { $detail.Dispose() }
            }
            $caption = if ($column -eq 3 -or $column -eq 5) { 'PATH A' } elseif ($column -eq 4 -or $column -eq 6) { 'PATH B' }
                else { 'BASE' }
            $graphics.DrawString($caption, $small, [System.Drawing.Brushes]::White,
                [single]($x + 75), [single]($y + 211))
        }
    }
    $sheet.Save((Join-Path $PSScriptRoot 'M11_Tower_Comparison.png'), [System.Drawing.Imaging.ImageFormat]::Png)
} finally {
    $font.Dispose(); $small.Dispose(); $graphics.Dispose(); $sheet.Dispose()
}
