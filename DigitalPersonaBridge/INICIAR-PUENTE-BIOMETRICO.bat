@echo off
chcp 65001 >nul
title DigitalPersona U.are.U 4500 - Puente WebSocket
cd /d "%~dp0"
cls
echo ===================================================================
echo     DIGITALPERSONA U.ARE.U 4500 - PUENTE LOCAL WEBSOCKET
echo     Servicio de Hardware Biométrico para GymPro / GymWeb
echo ===================================================================
echo.
echo Iniciando puente en ws://localhost:8080...
echo (Mantén esta ventana abierta mientras captures huellas en GymPro)
echo.

if exist "%~dp0DigitalPersonaBridge.exe" (
    "%~dp0DigitalPersonaBridge.exe"
) else if exist "%~dp0PuenteBiometrico\DigitalPersonaBridge.exe" (
    cd "%~dp0PuenteBiometrico"
    DigitalPersonaBridge.exe
) else if exist "%~dp0publish\DigitalPersonaBridge.exe" (
    cd "%~dp0publish"
    DigitalPersonaBridge.exe
) else if exist "%~dp0..\PuenteBiometrico\DigitalPersonaBridge.exe" (
    cd "%~dp0..\PuenteBiometrico"
    DigitalPersonaBridge.exe
) else if exist "%~dp0..\DigitalPersonaBridge\publish\DigitalPersonaBridge.exe" (
    cd "%~dp0..\DigitalPersonaBridge\publish"
    DigitalPersonaBridge.exe
) else (
    echo [ERROR] No se encontro DigitalPersonaBridge.exe en esta carpeta.
    echo Asegurate de que los archivos del puente biometrico esten presentes.
    echo.
)

pause
