param([string]$ProjectRoot = (Split-Path (Split-Path $PSScriptRoot)))

Add-Type -AssemblyName System.Drawing
$directory = Join-Path $ProjectRoot 'Assets/_Game/Art/Textures/Intro'
New-Item -ItemType Directory -Force -Path $directory | Out-Null

function New-Brush([string]$Color) {
    [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml($Color))
}

function Paint-Polygon($Graphics, [string]$Color, [int[]]$Coordinates) {
    [System.Drawing.Point[]]$points = for ($i = 0; $i -lt $Coordinates.Count; $i += 2) {
        [System.Drawing.Point]::new($Coordinates[$i], $Coordinates[$i + 1])
    }
    $ink = New-Brush $Color
    try { $Graphics.FillPolygon($ink, $points) } finally { $ink.Dispose() }
}

function Paint-Type($Graphics, [string]$Content, [string]$Color, [int]$Size, [int]$X, [int]$Y,
        [string]$Face = 'Arial Narrow', [string]$Style = 'Bold') {
    $font = [System.Drawing.Font]::new($Face, $Size, [System.Drawing.FontStyle]$Style,
        [System.Drawing.GraphicsUnit]::Pixel)
    $ink = New-Brush $Color
    try { $Graphics.DrawString($Content, $font, $ink, $X, $Y) }
    finally { $ink.Dispose(); $font.Dispose() }
}

function Write-Poster([string]$Title, [int]$Seed, [scriptblock]$Illustrate) {
    $image = [System.Drawing.Bitmap]::new(384, 512)
    $graphics = [System.Drawing.Graphics]::FromImage($image)
    $random = [System.Random]::new($Seed)
    try {
        $graphics.SmoothingMode = 'HighQuality'
        $graphics.TextRenderingHint = 'AntiAliasGridFit'
        & $Illustrate $graphics
        $graphics.ResetTransform()
        for ($i = 0; $i -lt 8200; $i++) {
            $x = $random.Next(384)
            $y = $random.Next(512)
            $tone = $image.GetPixel($x, $y)
            $paper = [System.Drawing.Color]::FromArgb(190, 169, 132)
            $speck = 0.06 + $random.NextDouble() * 0.28
            $image.SetPixel($x, $y, [System.Drawing.Color]::FromArgb(
                [int]($tone.R + ($paper.R - $tone.R) * $speck),
                [int]($tone.G + ($paper.G - $tone.G) * $speck),
                [int]($tone.B + ($paper.B - $tone.B) * $speck)))
        }
        $image.Save((Join-Path $directory "$Title.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    } finally {
        $graphics.Dispose()
        $image.Dispose()
    }
}

Write-Poster 'Quarry 09' 19631 {
    param($g)
    $g.Clear([System.Drawing.ColorTranslator]::FromHtml('#201D1D'))
    Paint-Polygon $g '#9C4938' @(25,108, 351,108, 350,389, 24,389)
    Paint-Polygon $g '#713B36' @(25,210, 351,127, 351,270, 24,374)
    Paint-Polygon $g '#C3A979' @(47,352, 116,270, 302,157, 334,162, 293,228, 129,346)
    Paint-Polygon $g '#252423' @(35,340, 90,277, 153,230, 168,221, 175,239, 148,275, 91,324, 127,362)
    Paint-Polygon $g '#333132' @(346,189, 288,172, 238,188, 192,221, 183,251, 194,257, 227,225, 273,215, 308,238, 346,231)
    Paint-Polygon $g '#E3C69B' @(156,246, 180,204, 172,232, 198,223, 172,255, 176,236)
    Paint-Type $g 'КАРЬЕР' '#CBAB76' 66 13 14
    Paint-Type $g '09' '#AA5140' 35 296 63
    Paint-Type $g 'В ЗАЛЕ НИЖЕ УРОВНЯ УЛИЦЫ' '#C1B5A1' 18 28 410
    Paint-Type $g 'КОНЦЕРТ  /  20:30' '#9D8B76' 18 28 458 'Consolas' 'Regular'
}

Write-Poster 'Low Ceiling' 99031 {
    param($g)
    $g.Clear([System.Drawing.ColorTranslator]::FromHtml('#9CA397'))
    Paint-Polygon $g '#263937' @(16,19, 364,19, 364,494, 16,494)
    Paint-Polygon $g '#BBC2A6' @(26,137, 354,137, 354,373, 26,373)
    Paint-Polygon $g '#748879' @(26,229, 354,229, 354,373, 26,373)
    Paint-Polygon $g '#485851' @(34,236, 192,180, 350,236, 192,275)
    Paint-Polygon $g '#314440' @(34,236, 192,275, 192,360, 34,327)
    Paint-Polygon $g '#506E62' @(192,275, 350,236, 350,326, 192,360)
    for ($i = 0; $i -lt 13; $i++) {
        $x = 50 + $i * 22
        $y = 264 + [Math]::Abs(6 - $i) * 2
        Paint-Polygon $g '#BCAC83' @($x,$y, ($x+6),($y+1), ($x+6),($y+25), $x,($y+24))
    }
    Paint-Type $g 'НИЗКИЙ' '#BFC5B0' 45 26 23
    Paint-Type $g 'ПОТОЛОК' '#E3D8B1' 53 24 68
    Paint-Type $g 'КОМНАТНАЯ ЗАПИСЬ' '#D7CCAC' 24 27 388
    Paint-Type $g 'СТОРОНА A / 04' '#A5AB96' 18 28 447 'Consolas' 'Regular'
}

$display = [System.Drawing.Bitmap]::new(384, 216)
$graphics = [System.Drawing.Graphics]::FromImage($display)
try {
    $graphics.SmoothingMode = 'HighQuality'
    $graphics.TextRenderingHint = 'AntiAliasGridFit'
    $graphics.Clear([System.Drawing.ColorTranslator]::FromHtml('#142622'))
    Paint-Polygon $graphics '#293D35' @(14,15, 369,15, 369,201, 14,201)
    Paint-Polygon $graphics '#182B26' @(24,24, 360,24, 360,77, 24,77)
    Paint-Polygon $graphics '#172D28' @(24,91, 360,91, 360,156, 24,156)
    Paint-Type $graphics 'ДОРОЖКА 04' '#8DA494' 20 33 33 'Arial Narrow' 'Bold'
    Paint-Type $graphics '01:13 / 03:42' '#749082' 13 249 47 'Consolas' 'Regular'
    for ($i = 0; $i -lt 74; $i++) {
        $x = 35 + 4 * $i
        $amp = [int](2 + 19 * [Math]::Abs([Math]::Sin($i * 3.43) * [Math]::Sin($i * 0.26)))
        $tone = if ($i -lt 26) { '#80A18B' } else { '#536C61' }
        Paint-Polygon $graphics $tone @($x,(124-$amp), ($x+2),(124-$amp), ($x+2),(124+$amp), $x,(124+$amp))
    }
    Paint-Polygon $graphics '#8DA494' @(34,168, 34,188, 50,178)
    Paint-Polygon $graphics '#546D5D' @(74,176, 340,176, 340,179, 74,179)
    Paint-Polygon $graphics '#839F8A' @(74,176, 167,176, 167,179, 74,179)
    $display.Save((Join-Path $directory 'Idle display.png'), [System.Drawing.Imaging.ImageFormat]::Png)
} finally {
    $graphics.Dispose()
    $display.Dispose()
}
