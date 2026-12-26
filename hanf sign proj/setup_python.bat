@echo off
setlocal
cd /d "%~dp0"
title Set up ASL Python Environment

echo =======================================================
echo       ASL Hand Sign Detection - Python Setup
echo =======================================================
echo.

py -3.11 --version >nul 2>&1
if errorlevel 1 (
    echo [ERROR] Python 3.11 was not found.
    echo Install Python 3.11 from https://www.python.org/downloads/
    echo During installation, enable "Add Python to PATH".
    pause
    exit /b 1
)

if not exist ".venv\Scripts\python.exe" (
    echo Creating project virtual environment...
    py -3.11 -m venv .venv
    if errorlevel 1 goto :error
)

echo Upgrading pip...
".venv\Scripts\python.exe" -m pip install --upgrade pip
if errorlevel 1 goto :error

echo Installing project dependencies...
".venv\Scripts\python.exe" -m pip install -r python\requirements.txt
if errorlevel 1 goto :error

echo.
echo [SUCCESS] Python environment is ready.
echo You can now open the Unity project and press Play.
echo.
pause
exit /b 0

:error
echo.
echo [ERROR] Python setup failed. Read the error above and try again.
pause
exit /b 1
