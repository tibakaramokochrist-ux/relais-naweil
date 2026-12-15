@echo off
rem Double-clique sur ce fichier pour installer (la premiere fois) et lancer Relais.
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0outils\lancer.ps1"
if errorlevel 1 pause
