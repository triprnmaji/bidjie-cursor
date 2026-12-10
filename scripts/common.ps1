$script:BidjieCursorKeys = @(
    "Arrow",
    "Hand",
    "Wait",
    "AppStarting",
    "IBeam",
    "No",
    "Help",
    "Crosshair",
    "SizeNS",
    "SizeWE",
    "SizeNWSE",
    "SizeNESW",
    "SizeAll"
)

function Test-CustomCursorPackPath {
    param([string]$PathValue)
    if ([string]::IsNullOrEmpty($PathValue)) { return $false }
    return ($PathValue -like "*\Bidjie\*") -or ($PathValue -like "*\Spermie\*") -or ($PathValue -like "*\CuteTestis\*")
}

function Get-WindowsDefaultCursorMap {
    $winCursors = Join-Path $env:WINDIR "Cursors"
    $candidates = @{
        Arrow       = "aero_arrow.cur"
        Hand        = "aero_link.cur"
        Wait        = "aero_busy.ani"
        AppStarting = "aero_working.ani"
        IBeam       = ""
        No          = "aero_unavail.cur"
        Help        = "aero_helpsel.cur"
        Crosshair   = ""
        SizeNS      = "aero_ns.cur"
        SizeWE      = "aero_ew.cur"
        SizeNWSE    = "aero_nwse.cur"
        SizeNESW    = "aero_nesw.cur"
        SizeAll     = "aero_move.cur"
    }
    $result = @{}
    foreach ($key in $script:BidjieCursorKeys) {
        $f = $candidates[$key]
        if (-not [string]::IsNullOrEmpty($f)) {
            $full = Join-Path $winCursors $f
            $result[$key] = if (Test-Path $full) { $full } else { "" }
        } else {
            $result[$key] = ""
        }
    }
    return $result
}

function Set-BidjieWindowsCursorsAndSize {
    param(
        [hashtable]$CursorMap,
        [int]$CursorSize,
        [switch]$MarkWindowsDefault
    )

    $regPath = "HKCU:\Control Panel\Cursors"
    foreach ($key in $script:BidjieCursorKeys) {
        $val = ""
        if ($CursorMap.ContainsKey($key) -and $null -ne $CursorMap[$key]) {
            $val = [string]$CursorMap[$key]
        }
        Set-ItemProperty -Path $regPath -Name $key -Value $val
    }
    Set-ItemProperty -Path $regPath -Name "CursorBaseSize" -Value $CursorSize -Type DWord
    if ($MarkWindowsDefault) {
        Set-ItemProperty -Path $regPath -Name "(default)" -Value "Windows Default"
        Set-ItemProperty -Path $regPath -Name "Scheme Source" -Value 2 -Type DWord
    }

    if (-not ("BidjieWin32Cursor" -as [type])) {
        Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;

public static class BidjieWin32Cursor {
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);
}
"@
    }

    $okSize = [BidjieWin32Cursor]::SystemParametersInfo(0x2029, 0, [IntPtr]$CursorSize, 0x03)
    if (-not $okSize) { throw "Gagal mengatur ukuran cursor ($CursorSize px)." }

    $ok = [BidjieWin32Cursor]::SystemParametersInfo(0x0057, 0, [IntPtr]::Zero, 0x02)
    if (-not $ok) { throw "Gagal merefresh cursor." }
}
