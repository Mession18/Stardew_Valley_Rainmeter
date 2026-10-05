@echo off
setlocal
cd /d "%~dp0"
py -3 "%~dp0tools\test.py" %*
set "RESULT=%ERRORLEVEL%"
pause
exit /b %RESULT%
