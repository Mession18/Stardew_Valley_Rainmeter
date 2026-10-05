@echo off
setlocal
cd /d "%~dp0"
py -3 "%~dp0tools\build.py" %*
set "RESULT=%ERRORLEVEL%"
pause
exit /b %RESULT%
