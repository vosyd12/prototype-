# Temporary, editable prototype art. User approval is required before calling these final assets.
# Run from any directory. Shapes are authored here; exported PNGs use existing Unity GUIDs.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$projectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$assetRoot = Join-Path $projectRoot 'Assets/Resources/PrototypeItems'
$ink = '#38505B'
function Brush([string]$color) { return [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($color)) }
function Ellipse($x,$y,$w,$h,[string]$color,[bool]$outline=$true) {
    $brush = Brush $color
    $canvasGraphics.FillEllipse($brush,[single]$x,[single]$y,[single]$w,[single]$h)
    $brush.Dispose()
    if ($outline) { $canvasGraphics.DrawEllipse($outlinePen,[single]$x,[single]$y,[single]$w,[single]$h) }
}
function Box($x,$y,$w,$h,[string]$color) {
    $brush = Brush $color
    $canvasGraphics.FillRectangle($brush,[single]$x,[single]$y,[single]$w,[single]$h)
    $canvasGraphics.DrawRectangle($outlinePen,[single]$x,[single]$y,[single]$w,[single]$h)
    $brush.Dispose()
}
function Polygon([single[]]$coordinates,[string]$color) {
    $points = [Drawing.PointF[]]::new($coordinates.Length / 2)
    for ($i=0;$i -lt $points.Length;$i++) { $points[$i] = [Drawing.PointF]::new($coordinates[$i*2],$coordinates[$i*2+1]) }
    $brush = Brush $color
    $canvasGraphics.FillPolygon($brush,$points)
    $canvasGraphics.DrawPolygon($outlinePen,$points)
    $brush.Dispose()
}
function Stroke($x1,$y1,$x2,$y2,[string]$color,$width=4) {
    $pen = [Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml($color),[single]$width)
    $pen.StartCap = $pen.EndCap = [Drawing.Drawing2D.LineCap]::Round
    $canvasGraphics.DrawLine($pen,[single]$x1,[single]$y1,[single]$x2,[single]$y2)
    $pen.Dispose()
}
function Face([string]$pose,[bool]$goblin) {
    $eyeY = 64
    if ($pose -eq 'waiting') {
        Stroke 45 $eyeY 53 $eyeY $ink 4
        Stroke 76 $eyeY 84 $eyeY $ink 4
    } else {
        Ellipse 47 59 5 12 $ink $false
        Ellipse 77 59 5 12 $ink $false
    }
    if ($pose -eq 'open_mouth') {
        Ellipse 54 77 21 18 '#57344C' $false
        Ellipse 59 87 12 5 '#FA97B9' $false
    } elseif ($pose -eq 'waiting') {
        Ellipse 59 79 11 6 '#57344C' $false
    } else {
        Stroke 59 80 64 83 $ink 3
        Stroke 64 83 70 80 $ink 3
    }
    if ($goblin) { Polygon @(43,76,47,82,50,76) '#FFF4DA'; Polygon @(77,76,81,82,84,76) '#FFF4DA' }
}
$ids = @('dumbbell','pink_dumbbell','earth','wind','lightning','goblin','goblin_waiting','goblin_open_mouth',
    'magic_sigil','keen_lens','ruin_jewel','lasting_hourglass','spell_core','bond_necklace','rally_banner',
    'resonant_crystal','ward_emblem','honing_stone','slime','slime_waiting','slime_open_mouth')
$template = [IO.File]::ReadAllText((Join-Path $assetRoot 'slime.png.meta'))
foreach ($id in $ids) {
    $path = Join-Path $assetRoot ($id + '.png')
    if (-not (Test-Path -LiteralPath ($path + '.meta'))) {
        $meta = [regex]::Replace($template,'(?m)^guid: [a-f0-9]+',('guid: ' + [Guid]::NewGuid().ToString('N')))
        [IO.File]::WriteAllText($path + '.meta',$meta,[Text.UTF8Encoding]::new($false))
    }
    $bitmap = [Drawing.Bitmap]::new(128,128)
    $canvasGraphics = [Drawing.Graphics]::FromImage($bitmap)
    $canvasGraphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $canvasGraphics.Clear([Drawing.Color]::Transparent)
    $outlinePen = [Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml($ink),3)
    $outlinePen.LineJoin = [Drawing.Drawing2D.LineJoin]::Round
    Ellipse 19 105 90 10 '#DCE9E5' $false
    switch -Regex ($id) {
        '^slime' {
            Ellipse 18 29 93 79 '#D46B98'
            Ellipse 17 25 88 77 '#FA9BC2'
            Ellipse 30 35 29 13 '#FFE7F0' $false
            Ellipse 28 73 14 7 '#F17DA8' $false
            Ellipse 89 73 12 7 '#F17DA8' $false
            Face ($id -replace '^slime_?','') $false
            break
        }
        '^goblin' {
            Box 43 89 41 19 '#B28156'
            Box 40 105 18 6 '#685148'; Box 72 105 18 6 '#685148'
            Polygon @(29,43,8,35,23,68,35,65) '#93CD75'
            Polygon @(98,43,120,35,104,68,94,65) '#93CD75'
            Ellipse 29 26 70 70 '#98D77B'
            Ellipse 38 33 24 10 '#C9F0B8' $false
            Stroke 105 105 113 72 '#795734' 7
            Ellipse 104 58 16 25 '#C49A62'
            Face ($id -replace '^goblin_?','') $true
            break
        }
        '^(pink_)?dumbbell$' {
            $metal = if ($id -eq 'pink_dumbbell') { '#ED96B6' } else { '#8FA9BC' }
            Box 38 56 51 17 '#C5D8DF'
            Box 17 43 22 43 $metal; Box 89 43 22 43 $metal
            Stroke 24 50 24 77 '#ECF3EF' 3; Stroke 96 50 96 77 '#ECF3EF' 3
            break
        }
        '^earth$' {
            Polygon @(64,20,103,51,96,94,61,109,25,86,23,49) '#BF9B67'
            Polygon @(64,20,62,66,23,49) '#E3C89C'
            Stroke 62 66 96 94 '#8D7258' 3; Stroke 62 66 61 109 '#8D7258' 3
            break
        }
        '^wind$' {
            Ellipse 22 25 84 77 '#BCE6CF'
            Stroke 35 49 88 49 '#438D83' 6; Stroke 29 65 76 65 '#438D83' 6
            Stroke 44 81 91 81 '#438D83' 6
            Ellipse 77 38 17 12 '#ECFFF0' $false
            break
        }
        '^lightning$' {
            Ellipse 23 24 82 82 '#EAD9FF'
            Polygon @(68,22,39,67,60,67,49,105,91,55,69,55,81,22) '#FFE391'
            break
        }
        '^magic_sigil$' {
            Ellipse 21 22 86 86 '#B9DCEB'; Ellipse 29 30 70 70 '#EAF8FF'
            Polygon @(64,37,88,79,40,79) '#C3A9ED'
            Ellipse 58 57 12 12 '#FFE8A0'
            Stroke 64 16 64 25 '#6A7CA1' 4; Stroke 17 65 26 65 '#6A7CA1' 4
            Stroke 102 65 111 65 '#6A7CA1' 4
            break
        }
        '^keen_lens$' {
            Stroke 79 81 106 108 '#A47B56' 14
            Ellipse 18 18 76 76 '#E3C68C'; Ellipse 27 27 58 58 '#ACDEED'
            Stroke 39 39 61 31 '#ECFFFF' 6
            break
        }
        '^ruin_jewel$' {
            Polygon @(45,23,84,23,108,57,66,108,22,57) '#E89EB4'
            Polygon @(45,23,64,58,22,57) '#FFD8DD'
            Polygon @(84,23,64,58,108,57) '#B973A3'
            Stroke 64 58 66 108 '#9D608B' 3
            break
        }
        '^lasting_hourglass$' {
            Polygon @(39,27,91,27,82,48,68,62,82,79,91,101,39,101,47,79,60,62,47,48) '#C1E2E6'
            Polygon @(48,39,82,39,65,57) '#E9C380'
            Polygon @(47,95,65,73,83,95) '#E9C380'
            Box 32 19 66 10 '#BC9260'; Box 32 101 66 10 '#BC9260'
            break
        }
        '^spell_core$' {
            Ellipse 19 18 90 90 '#D0C3EE'; Ellipse 29 28 70 70 '#9F87D3'
            Polygon @(64,34,72,56,94,64,72,72,64,94,56,72,34,64,56,56) '#FFEDAF'
            Ellipse 42 36 15 9 '#F4E9FF' $false
            break
        }
        '^bond_necklace$' {
            Ellipse 28 22 73 70 '#F7E5B9'; Ellipse 36 28 57 56 '#FFFFFF'
            Ellipse 40 70 29 27 '#ED9EAD'; Ellipse 61 70 29 27 '#ED9EAD'
            Polygon @(43,87,65,110,87,87) '#ED9EAD'
            break
        }
        '^rally_banner$' {
            Stroke 34 18 34 109 '#A98560' 8
            Polygon @(39,22,106,22,91,47,106,72,39,72) '#D799B7'
            Polygon @(67,32,71,43,84,44,74,52,77,63,66,56,56,62,58,50,49,43,62,42) '#FFE7A5'
            break
        }
        '^resonant_crystal$' {
            Ellipse 23 28 82 73 '#E6CB8D'
            Polygon @(64,17,91,59,64,108,37,59) '#94DCD8'
            Polygon @(64,17,64,65,37,59) '#D6FFFF'
            Stroke 64 65 91 59 '#65B2C5' 3
            break
        }
        '^ward_emblem$' {
            Polygon @(64,17,105,33,100,76,84,96,64,111,44,96,28,76,23,33) '#91BCCC'
            Polygon @(64,29,93,41,88,73,64,96,41,73,35,41) '#D5EAF2'
            Polygon @(64,43,79,68,64,83,49,68) '#AAA4D8'
            break
        }
        '^honing_stone$' {
            Polygon @(25,58,74,30,106,52,106,85,56,110,25,88) '#ABB9CA'
            Polygon @(25,58,74,30,106,52,56,80) '#DEE6ED'
            Stroke 45 58 73 42 '#F6FFFF' 4
            Stroke 68 85 94 72 '#788CA6' 4
            break
        }
    }
    $bitmap.Save($path,[Drawing.Imaging.ImageFormat]::Png)
    $outlinePen.Dispose(); $canvasGraphics.Dispose(); $bitmap.Dispose()
}
Write-Output ('Exported ' + $ids.Count + ' temporary icons.')
