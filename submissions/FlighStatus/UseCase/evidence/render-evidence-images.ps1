# Renders each evidence text/json/log file into a PNG image using GDI+ (System.Drawing).
# Run with Windows PowerShell: powershell -NoProfile -ExecutionPolicy Bypass -File render-evidence-images.ps1
Add-Type -AssemblyName System.Drawing

$evidence = $PSScriptRoot
if (-not $evidence) { $evidence = (Get-Location).Path }
$imgDir = Join-Path $evidence 'images'
New-Item -ItemType Directory -Force -Path $imgDir | Out-Null

function Render-TextToImage {
    param(
        [string]$Title,
        [string[]]$Lines,
        [string]$OutFile
    )

    $font      = New-Object System.Drawing.Font('Consolas', 13, [System.Drawing.FontStyle]::Regular)
    $titleFont = New-Object System.Drawing.Font('Segoe UI', 16, [System.Drawing.FontStyle]::Bold)

    $padding   = 24
    $lineH     = 20
    $titleH    = 40

    # Measure width using a scratch bitmap.
    $scratch = New-Object System.Drawing.Bitmap 1, 1
    $g0 = [System.Drawing.Graphics]::FromImage($scratch)
    $maxWidth = [int]$g0.MeasureString($Title, $titleFont).Width
    foreach ($l in $Lines) {
        $w = [int]$g0.MeasureString($l, $font).Width
        if ($w -gt $maxWidth) { $maxWidth = $w }
    }
    $g0.Dispose(); $scratch.Dispose()

    $width  = [Math]::Min([Math]::Max($maxWidth + ($padding * 2), 520), 2200)
    $height = $titleH + ($Lines.Count * $lineH) + ($padding * 2)

    $bmp = New-Object System.Drawing.Bitmap $width, $height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit
    $g.Clear([System.Drawing.Color]::FromArgb(255, 30, 30, 30))

    # Title bar
    $titleBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 86, 156, 214))
    $g.DrawString($Title, $titleFont, $titleBrush, $padding, $padding)

    $accent = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 60, 60, 60))
    $g.FillRectangle($accent, $padding, ($padding + $titleH - 6), ($width - ($padding * 2)), 2)

    $y = $padding + $titleH
    foreach ($l in $Lines) {
        $color = [System.Drawing.Color]::FromArgb(255, 220, 220, 220)
        if ($l -match 'Passed!|PASS|200|OnTime')      { $color = [System.Drawing.Color]::FromArgb(255, 106, 200, 106) }
        if ($l -match 'Failed:\s*[1-9]|FAIL|Exception') { $color = [System.Drawing.Color]::FromArgb(255, 224, 108, 108) }
        if ($l -match '\b400\b|warn:|Unknown|Delayed')  { $color = [System.Drawing.Color]::FromArgb(255, 220, 180, 90) }
        $brush = New-Object System.Drawing.SolidBrush $color
        $g.DrawString($l, $font, $brush, $padding, $y)
        $brush.Dispose()
        $y += $lineH
    }

    $g.Dispose()
    $bmp.Save($OutFile, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Output "wrote $OutFile"
}

# 1. Test results
$testLines = Get-Content (Join-Path $evidence '01-dotnet-test.txt')
Render-TextToImage -Title 'dotnet test - 31 passed, 0 failed' -Lines $testLines `
    -OutFile (Join-Path $imgDir '01-dotnet-test.png')

# 2. Test list
$listLines = Get-Content (Join-Path $evidence '02-test-list.txt')
Render-TextToImage -Title 'Test cases (31 total)' -Lines $listLines `
    -OutFile (Join-Path $imgDir '02-test-list.png')

# 3. API responses (compact summary)
$api = Get-Content (Join-Path $evidence '03-api-responses.json') -Raw | ConvertFrom-Json
$apiLines = @('Flight  Status      Source        Gate   Terminal  DelayReason')
$apiLines += '----------------------------------------------------------------------'
foreach ($p in $api.PSObject.Properties) {
    $v = $p.Value
    $src = if ($v.source) { $v.source } else { '(none)' }
    $gate = if ($v.gate) { $v.gate } else { '-' }
    $term = if ($v.terminal) { $v.terminal } else { '-' }
    $dr = if ($v.delayReason) { $v.delayReason } else { '-' }
    $apiLines += ('{0,-7} {1,-11} {2,-13} {3,-6} {4,-9} {5}' -f `
        $p.Name, $v.status, $src, $gate, $term, $dr)
}
Render-TextToImage -Title 'Live API responses  GET /flights/status' -Lines $apiLines `
    -OutFile (Join-Path $imgDir '03-api-responses.png')

# 4. Validation
$val = Get-Content (Join-Path $evidence '04-validation.json') -Raw | ConvertFrom-Json
$valLines = @('Case                     HTTP   Body')
$valLines += '----------------------------------------------------------------------'
foreach ($c in $val) {
    $flatBody = ($c.body -replace '\s+', ' ').Trim()
    $valLines += ('{0,-24} {1,-6} {2}' -f $c.case, $c.httpStatus, $flatBody)
}
Render-TextToImage -Title 'Input validation  (400 Bad Request)' -Lines $valLines `
    -OutFile (Join-Path $imgDir '04-validation.png')

# 5. Server log key lines (Operate)
$logKey = Select-String -Path (Join-Path $evidence '05-api-server.log') `
    -Pattern 'Provider AeroTrack failed|returning Unknown|Selected (AeroTrack|QuickFlight)|status code 400|upstream timeout' |
    Select-Object -ExpandProperty Line | ForEach-Object { $_.Trim() }
Render-TextToImage -Title 'Server log  graceful failure and selection (Operate)' -Lines $logKey `
    -OutFile (Join-Path $imgDir '05-api-server-log.png')

Write-Output 'done'
