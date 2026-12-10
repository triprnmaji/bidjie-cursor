@echo off
pushd "%~dp0"
echo Mengembalikan cursor dari Bidjie ke setelan awal...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\reset_cursor.ps1"
if %errorlevel% neq 0 (
    echo [ERROR] Gagal mereset cursor.
    popd
    pause
    exit /b %errorlevel%
)
echo Selesai!
timeout /t 2 >nul 2>&1
popd
