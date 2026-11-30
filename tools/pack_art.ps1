# 把 Tray\ 立绘批量缩到 256、输出到 src\FigurineMod\art\（作为 PNG 内嵌资源打进 DLL）。
# 注意：不能打成自定义二进制包 —— ModLoader 扫描器会把"未知格式且高熵"的内嵌资源
#       记为 opaque-resource 硬拦截；单张 PNG 才是它认可的白名单格式。
# 用法：powershell -ExecutionPolicy Bypass -File tools\pack_art.ps1 -Source "...\Tray" -Out "src\FigurineMod\art"
param(
    [Parameter(Mandatory = $true)][string]$Source,
    [Parameter(Mandatory = $true)][string]$Out,
    [int]$MaxSize = 256,
    # 原尺寸直接复制的素材目录（如 Big\，256×256 卡片用），不缩放
    [string]$ExtraSource = ""
)

Add-Type -AssemblyName System.Drawing
if (Test-Path $Out) { Remove-Item $Out -Recurse -Force }
New-Item -ItemType Directory -Force $Out | Out-Null

$files = Get-ChildItem $Source -Recurse -File -Filter *.png | Sort-Object FullName
if ($files.Count -eq 0) { throw "no png under $Source" }

Write-Host ("packing {0} images -> {1}" -f $files.Count, $Out)
$i = 0
foreach ($f in $files) {
    $i++
    $key = [IO.Path]::GetFileNameWithoutExtension($f.Name)
    $dst = Join-Path $Out ($key + ".png")
    if (Test-Path $dst) { throw ("duplicate key: " + $key) }

    $img = [System.Drawing.Image]::FromFile($f.FullName)
    try {
        $w = $img.Width
        $h = $img.Height
        # 尺寸没超上限：原样拷贝，保证与作者原图逐像素一致
        if ($w -le $MaxSize -and $h -le $MaxSize) {
            $img.Dispose()
            $img = $null
            Copy-Item $f.FullName $dst
            if (($i % 50) -eq 0) { Write-Host ("  {0}/{1}" -f $i, $files.Count) }
            continue
        }
        if ($w -gt $MaxSize -or $h -gt $MaxSize) {
            $k = [Math]::Min($MaxSize / $w, $MaxSize / $h)
            $w = [int][Math]::Round($img.Width * $k)
            $h = [int][Math]::Round($img.Height * $k)
        }
        $bmp = New-Object System.Drawing.Bitmap $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.Clear([System.Drawing.Color]::Transparent)
        $g.DrawImage($img, 0, 0, $w, $h)
        $g.Dispose()
        $bmp.Save($dst, [System.Drawing.Imaging.ImageFormat]::Png)
        $bmp.Dispose()
    }
    finally { if ($null -ne $img) { $img.Dispose() } }
    if (($i % 50) -eq 0) { Write-Host ("  {0}/{1}" -f $i, $files.Count) }
}

if ($ExtraSource -ne "" -and (Test-Path $ExtraSource)) {
    $extra = Get-ChildItem $ExtraSource -File -Filter *.png | Sort-Object FullName
    Write-Host ("copying {0} originals from {1}" -f $extra.Count, $ExtraSource)
    foreach ($f in $extra) {
        $dst = Join-Path $Out ($f.BaseName + ".png")
        if (Test-Path $dst) { throw ("duplicate key: " + $f.BaseName) }
        Copy-Item $f.FullName $dst
    }
}

$sum = (Get-ChildItem $Out -File | Measure-Object Length -Sum).Sum
Write-Host ("done: {0} png, {1:N1} MB" -f (Get-ChildItem $Out -File).Count, ($sum / 1MB))
