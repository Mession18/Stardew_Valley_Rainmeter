@echo off
setlocal
cd /d "%~dp0"
py -3 "%~dp0tools\deploy.py" %*
set "RESULT=%ERRORLEVEL%"
if not "%RESULT%"=="0" echo Deployment failed. Existing backups are in the backups folder.
pause
exit /b %RESULT%
