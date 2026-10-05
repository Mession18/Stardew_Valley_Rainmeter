@echo off
setlocal
cd /d "%~dp0"
py -3 "%~dp0tools\deploy.py" --restore
set "RESULT=%ERRORLEVEL%"
if not "%RESULT%"=="0" echo Restore did not complete. See the error above.
pause
exit /b %RESULT%
