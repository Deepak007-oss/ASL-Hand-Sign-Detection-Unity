@echo off
setlocal
cd /d "%~dp0"
title Retrain ASL Model and Export to Unity

set "PYTHON=.venv\Scripts\python.exe"
if not exist "%PYTHON%" (
    py -3.11 --version >nul 2>&1
    if errorlevel 1 (
        set "PYTHON=python"
    ) else (
        set "PYTHON=py -3.11"
    )
)

echo =======================================================
echo     Retraining ASL Neural Network (A through Z)
echo =======================================================
echo.

echo 1. Running model training...
%PYTHON% python\train_model.py
if errorlevel 1 goto :error

echo.
echo 2. Exporting ONNX and JSON weights to Unity...
%PYTHON% python\export_model.py
if errorlevel 1 goto :error

echo.
echo 3. Evaluating model performance...
%PYTHON% python\evaluate_model.py
if errorlevel 1 goto :error

echo.
echo [SUCCESS] Model trained and exported to Unity Assets.
pause
exit /b 0

:error
echo.
echo [ERROR] Training/export failed. Check Python dependencies and dataset files.
pause
exit /b 1
