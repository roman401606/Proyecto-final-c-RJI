@echo off
REM Instalador del Sistema de Gestion para Taller Mecanico (doble clic para instalar).
REM Ejecuta Instalar.ps1 permitiendo scripts solo para esta ejecucion.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Instalar.ps1" %*
pause
