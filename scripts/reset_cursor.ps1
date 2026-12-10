param(
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
. (Join-Path $scriptDir "common.ps1")

$backupPath = Join-Path $scriptDir "backup_cursors.json"
$restoreMap = @{}
$restoreSize = 32

if (Test-Path $backupPath) {
    $backup = Get-Content -Path $backupPath -Raw | ConvertFrom-Json
    foreach ($key in $script:BidjieCursorKeys) {
        if ($null -ne $backup.PSObject.Properties[$key] -and $null -ne $backup.$key) {
            $restoreMap[$key] = [string]$backup.$key
        } else {
            $restoreMap[$key] = ""
        }
    }
    if ($null -ne $backup.PSObject.Properties["CursorBaseSize"] -and $null -ne $backup.CursorBaseSize) {
        $restoreSize = [int]$backup.CursorBaseSize
    }
} else {
    foreach ($key in $script:BidjieCursorKeys) {
        $restoreMap[$key] = ""
    }
}

if ($DryRun) {
    Write-Host "[DryRun] Akan mengembalikan $($script:BidjieCursorKeys.Count) cursor + CursorBaseSize=$restoreSize"
    exit 0
}

Set-BidjieWindowsCursorsAndSize -CursorMap $restoreMap -CursorSize $restoreSize
Write-Host "Semua cursor ($($script:BidjieCursorKeys.Count) action, $restoreSize px) dikembalikan ke setelan sebelum Bidjie."
