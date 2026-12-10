param(
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
. (Join-Path $scriptDir "common.ps1")

$backupPath = Join-Path $scriptDir "backup_cursors.json"
$defaults = Get-WindowsDefaultCursorMap
$restoreMap = @{}
foreach ($k in $defaults.Keys) { $restoreMap[$k] = $defaults[$k] }
$restoreSize = 32
$poisoned = $false

if (Test-Path $backupPath) {
    $backup = Get-Content -Path $backupPath -Raw | ConvertFrom-Json
    foreach ($key in $script:BidjieCursorKeys) {
        if ($null -ne $backup.PSObject.Properties[$key] -and $null -ne $backup.$key) {
            $val = [string]$backup.$key
            if (Test-CustomCursorPackPath $val) {
                $poisoned = $true
            } else {
                $restoreMap[$key] = $val
            }
        }
    }
    if (-not $poisoned -and $null -ne $backup.PSObject.Properties["CursorBaseSize"] -and $null -ne $backup.CursorBaseSize) {
        $restoreSize = [int]$backup.CursorBaseSize
    }
}

if ($DryRun) {
    Write-Host "[DryRun] Arrow -> '$($restoreMap['Arrow'])', CursorBaseSize -> $restoreSize (poisoned=$poisoned)"
    exit 0
}

if ($poisoned -and (Test-Path $backupPath)) {
    Remove-Item -Force -ErrorAction SilentlyContinue $backupPath
}

Set-BidjieWindowsCursorsAndSize -CursorMap $restoreMap -CursorSize $restoreSize -MarkWindowsDefault
Write-Host "Semua cursor ($($script:BidjieCursorKeys.Count) action, $restoreSize px) berhasil dikembalikan ke Windows Default."
