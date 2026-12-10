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

$backup = @{}
if (Test-Path $backupPath) {
    $existing = Get-Content -Path $backupPath -Raw | ConvertFrom-Json
    foreach ($prop in $existing.PSObject.Properties) {
        $backup[$prop.Name] = $prop.Value
    }
}

$dirtyBackup = $false
foreach ($key in ($script:BidjieCursorKeys + @("CursorBaseSize"))) {
    if (-not $backup.ContainsKey($key)) {
        $backup[$key] = (Get-ItemProperty -Path $regPath -Name $key -ErrorAction SilentlyContinue).$key
        $dirtyBackup = $true
    }
}
if ($dirtyBackup) {
    $backup | ConvertTo-Json | Set-Content -Path $backupPath -Encoding UTF8
}

Set-BidjieWindowsCursorsAndSize -CursorMap $cursorMap -CursorSize $CursorSize
Write-Host "Berhasil pasang Bidjie Full Pack '$Variant' ($($script:BidjieCursorKeys.Count) action, $CursorSize px)."
