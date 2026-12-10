param(
    [ValidateSet("pink", "white")]
    [string]$Variant = "pink",
    [ValidateRange(32, 128)]
    [int]$CursorSize = 48,
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir = Split-Path -Parent $scriptDir
. (Join-Path $scriptDir "common.ps1")

$themeDir = Join-Path $rootDir "assets\$Variant"
$cursorMap = @{}
foreach ($key in $script:BidjieCursorKeys) {
    $ani = Join-Path $themeDir "$key.ani"
    if (-not (Test-Path $ani)) {
        throw "File cursor tidak ditemukan: $ani"
    }
    $cursorMap[$key] = $ani
}

$regPath = "HKCU:\Control Panel\Cursors"
$backupPath = Join-Path $scriptDir "backup_cursors.json"

if ($DryRun) {
    Write-Host "[DryRun] Theme valid ($($script:BidjieCursorKeys.Count) cursor): $themeDir ($CursorSize px)"
    exit 0
}

# Cek apakah backup sudah ada dan bebas dari path Bidjie/Spermie
$needWriteBackup = $true
if (Test-Path $backupPath) {
    $existing = Get-Content -Path $backupPath -Raw | ConvertFrom-Json
    $poisoned = $false
    foreach ($key in $script:BidjieCursorKeys) {
        if ($null -eq $existing.PSObject.Properties[$key]) { $poisoned = $true; break }
        if (Test-CustomCursorPackPath ([string]$existing.$key)) { $poisoned = $true; break }
    }
    if (-not $poisoned) { $needWriteBackup = $false }
}

if ($needWriteBackup) {
    $currentIsCustom = $false
    $currentMap = @{}
    foreach ($key in $script:BidjieCursorKeys) {
        $v = [string](Get-ItemProperty -Path $regPath -Name $key -ErrorAction SilentlyContinue).$key
        if (Test-CustomCursorPackPath $v) { $currentIsCustom = $true }
        $currentMap[$key] = $v
    }
    $curSize = (Get-ItemProperty -Path $regPath -Name "CursorBaseSize" -ErrorAction SilentlyContinue).CursorBaseSize
    if ($currentIsCustom) {
        $toSave = Get-WindowsDefaultCursorMap
        $toSave["CursorBaseSize"] = 32
    } else {
        $toSave = $currentMap
        $toSave["CursorBaseSize"] = if ($null -ne $curSize) { [int]$curSize } else { 32 }
    }
    $toSave | ConvertTo-Json | Set-Content -Path $backupPath -Encoding UTF8
}

Set-BidjieWindowsCursorsAndSize -CursorMap $cursorMap -CursorSize $CursorSize
Write-Host "Berhasil pasang Bidjie Full Pack '$Variant' ($($script:BidjieCursorKeys.Count) action, $CursorSize px)."
