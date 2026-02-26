@echo off
cd /d "%~dp0src\NeastCatalogEditor"
start "" dotnet run --configuration Release
