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

function Set-BidjieWindowsCursorsAndSize {
    param(
        [hashtable]$CursorMap,
        [int]$CursorSize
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
