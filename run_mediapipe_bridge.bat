@echo off
setlocal
cd /d "%~dp0"
title ASL MediaPipe Hands Real-Time Bridge

echo =======================================================
echo     Starting MediaPipe Hands Real-Time UDP Bridge
echo =======================================================
echo.

if exist ".venv\Scripts\python.exe" (
    set "PYTHON_EXE=.venv\Scripts\python.exe"
) else (
    py -3.11 --version >nul 2>&1
    if not errorlevel 1 (
        set "PYTHON_EXE=py -3.11"
    ) else (
        set "PYTHON_EXE=python"
    )
)

if "%PYTHON_EXE%"=="" (
    echo [ERROR] Python 3.11 was not found. Run setup_python.bat first.
    pause
    exit /b 1
)

echo Using: %PYTHON_EXE%
echo Streaming landmarks to Unity on UDP port 5052...
echo.
if exist ".venv\Scripts\python.exe" (
    ".venv\Scripts\python.exe" python\mediapipe_bridge.py --preview
) else (
    %PYTHON_EXE% python\mediapipe_bridge.py --preview
)

if errorlevel 1 (
    echo.
    echo [ERROR] The MediaPipe bridge stopped. Check the Python setup and webcam.
)
pause
endlocal
