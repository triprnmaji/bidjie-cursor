@echo off
pushd "%~dp0"
echo Memasang Bidjie Cursor (Pink)...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\apply_cursor.ps1" -Variant pink
if %errorlevel% neq 0 (
    echo [ERROR] Gagal memasang cursor.
    popd
    pause
    exit /b %errorlevel%
)
echo Selesai!
timeout /t 2 >nul 2>&1
popd
