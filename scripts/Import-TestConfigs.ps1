# Imports one test image per CLI option combination into a Bedrock world,
# gives the local player a map item for each new ID, then can launch the GUI.
param(
    [string]$World = 'C:\Users\Max\AppData\Local\Packages\Microsoft.MinecraftUWP_8wekyb3d8bbwe\LocalState\games\com.mojang\minecraftWorlds\41wBAKiCAAA=',
    [string]$Cmd = '',
    [string]$Gui = '',
    [long]$FirstId = 100,
    [switch]$SkipGui
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
if (-not $Cmd) {
    $Cmd = Join-Path $repo 'ImageMap4.WinForms\artifacts\x64-test\ImageMap-cmd.exe'
}
if (-not $Gui) {
    $Gui = Join-Path $repo 'ImageMap4.WinForms\artifacts\x64-test\ImageMap.exe'
}
if (-not (Test-Path -LiteralPath $Cmd)) { throw "ImageMap-cmd not found: $Cmd" }
if (-not (Test-Path -LiteralPath $World)) { throw "World folder not found: $World" }

Add-Type -AssemblyName System.Drawing
$images = Join-Path $PSScriptRoot 'test-images'
New-Item -ItemType Directory -Force -Path $images | Out-Null

function Save-Bitmap([string]$path, [int]$width, [int]$height, [scriptblock]$draw) {
    $bmp = New-Object System.Drawing.Bitmap $width, $height
    $bmp.MakeTransparent()
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::None
    $g.Clear([System.Drawing.Color]::Transparent)
    & $draw $g
    $g.Dispose()
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

$blocks = Join-Path $images 'blocks.png'
$wide = Join-Path $images 'wide.png'
$badge = Join-Path $images 'badge.png'
Save-Bitmap $blocks 16 16 {
    param($g)
    $colors = @(
        [System.Drawing.Color]::Red, [System.Drawing.Color]::Lime,
        [System.Drawing.Color]::Blue, [System.Drawing.Color]::Yellow
    )
    for ($y = 0; $y -lt 16; $y += 4) {
        for ($x = 0; $x -lt 16; $x += 4) {
            $brush = New-Object System.Drawing.SolidBrush $colors[(($x / 4) + ($y / 4)) % 4]
            $g.FillRectangle($brush, $x, $y, 4, 4)
            $brush.Dispose()
        }
    }
}
Save-Bitmap $wide 240 48 {
    param($g)
    for ($x = 0; $x -lt 240; $x++) {
        $hue = [int](360.0 * $x / 240.0)
        $c = [System.Drawing.Color]::FromArgb(255, [Math]::Min(255, $hue % 255), [Math]::Min(255, (255 - ($x % 255))), 80)
        $pen = New-Object System.Drawing.Pen $c
        $g.DrawLine($pen, $x, 0, $x, 47)
        $pen.Dispose()
    }
}
Save-Bitmap $badge 64 64 {
    param($g)
    $brush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 30, 90, 200))
    $g.FillEllipse($brush, 8, 8, 48, 48)
    $brush.Dispose()
}

# Bedrock stores full RGBA, so --algorithm and --dithering do not change the pixels.
# They are still invoked so those CLI switches are exercised.
$jobs = @(
    @{ Name = 'pixel-uniform';     Image = $blocks; Size = '1,1'; Scaling = 'pixel';   Fill = 'uniform'; Algorithm = 'good';      Dither = 'none';  Background = $null },
    @{ Name = 'bicubic-stretch';   Image = $blocks; Size = '1,1'; Scaling = 'bicubic'; Fill = 'stretch'; Algorithm = 'good';      Dither = 'none';  Background = $null },
    @{ Name = 'pixel-crop';        Image = $wide;   Size = '1,1'; Scaling = 'pixel';   Fill = 'crop';    Algorithm = 'good';      Dither = 'none';  Background = $null },
    @{ Name = 'pixel-uniform-wide';Image = $wide;   Size = '1,1'; Scaling = 'pixel';   Fill = 'uniform'; Algorithm = 'good';      Dither = 'none';  Background = $null },
    @{ Name = 'grid-2x1';          Image = $wide;   Size = '2,1'; Scaling = 'pixel';   Fill = 'stretch'; Algorithm = 'good';      Dither = 'none';  Background = $null },
    @{ Name = 'background-red';    Image = $badge;  Size = '1,1'; Scaling = 'pixel';   Fill = 'uniform'; Algorithm = 'good';      Dither = 'none';  Background = 'FF0000' },
    @{ Name = 'background-clear';  Image = $badge;  Size = '1,1'; Scaling = 'pixel';   Fill = 'uniform'; Algorithm = 'good';      Dither = 'none';  Background = '00000000' },
    @{ Name = 'grid-2x2';          Image = $blocks; Size = '2,2'; Scaling = 'bicubic'; Fill = 'crop';    Algorithm = 'good';      Dither = 'none';  Background = $null },
    @{ Name = 'oklab-floyd';       Image = $wide;   Size = '1,1'; Scaling = 'bicubic'; Fill = 'uniform'; Algorithm = 'oklab';     Dither = 'floyd'; Background = $null },
    @{ Name = 'euclidean-burks';   Image = $wide;   Size = '1,1'; Scaling = 'pixel';   Fill = 'uniform'; Algorithm = 'euclidean'; Dither = 'burks'; Background = $null }
)

$id = $FirstId
$manifest = New-Object System.Collections.Generic.List[string]
foreach ($job in $jobs) {
    $w, $h = $job.Size.Split(',')
    $count = [int]$w * [int]$h
    $last = $id + $count - 1
    $line = ('{0}-{1}  {2}  size={3} scaling={4} fill={5} algorithm={6} dither={7} background={8}' -f `
            $id, $last, $job.Name, $job.Size, $job.Scaling, $job.Fill, $job.Algorithm, $job.Dither, ($(if ($job.Background) { $job.Background } else { 'default' })))
    Write-Host $line
    $manifest.Add($line)
    $args = @(
        $World, '--import', $job.Image,
        '--size', $job.Size,
        '--scaling', $job.Scaling,
        '--fill', $job.Fill,
        '--algorithm', $job.Algorithm,
        '--dithering', $job.Dither,
        '--id', "$id"
    )
    if ($job.Background) { $args += @('--background', $job.Background) }
    & $Cmd @args
    if ($LASTEXITCODE -ne 0) { throw "Import failed for $($job.Name) (exit $LASTEXITCODE)" }
    $id = $last + 1
}

$created = @($FirstId..($id - 1))
$bin = Split-Path -Parent $Cmd
$env:PATH = "$bin;$env:PATH"
$resolve = [ResolveEventHandler]{
    param($sender, $event)
    $simple = ($event.Name -split ',')[0]
    $dll = Join-Path $bin ($simple + '.dll')
    if (Test-Path -LiteralPath $dll) { return [Reflection.Assembly]::LoadFrom($dll) }
    return $null
}
[AppDomain]::CurrentDomain.add_AssemblyResolve($resolve)
Push-Location $bin
$bedrock = $null
try {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $bin 'ImageMap.Core.dll'))
    $bedrock = New-Object ImageMap4.BedrockWorld $World
    $player = @($bedrock.GetInventories()) | Where-Object { $_.Name -eq 'Local player' } | Select-Object -First 1
    if ($null -eq $player) { throw 'Local player inventory was not found.' }
    $leaves = New-Object 'System.Collections.Generic.List[fNbt.NbtCompound]'
    foreach ($mapId in $created) {
        [void]$leaves.Add($bedrock.MakeMapLeaf([int64]$mapId))
    }
    $before = $player.FreeSlots
    $player.AddItems($leaves)
    $after = $player.FreeSlots
    Write-Host "Local player free slots: $before -> $after"
}
finally {
    if ($bedrock) { $bedrock.Close() }
    Pop-Location
}

$note = Join-Path $images 'manifest.txt'
$manifest.Add('')
$manifest.Add('Map items for these IDs were added to Local player.')
$manifest.Add('On Bedrock, algorithm and dithering do not change pixels (full RGBA).')
Set-Content -LiteralPath $note -Value $manifest -Encoding UTF8
Write-Host ''
Write-Host "Manifest: $note"
Write-Host "Map IDs $($created[0])-$($created[-1]) are in the world and in Local player."

if (-not $SkipGui) {
    if (-not (Test-Path -LiteralPath $Gui)) { throw "GUI not found: $Gui" }
    Start-Process -FilePath $Gui -ArgumentList $World
    Write-Host "GUI started."
}
