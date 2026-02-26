@echo off
setlocal
cd /d "%~dp0"
python normalize_audio.py %*
endlocal
