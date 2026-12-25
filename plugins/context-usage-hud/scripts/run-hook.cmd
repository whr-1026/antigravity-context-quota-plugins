@echo off
where agy-node >nul 2>nul
if %errorlevel%==0 (
  call agy-node "%~dp0hook-track.mjs"
  exit /b 0
)
where node >nul 2>nul
if %errorlevel%==0 (
  node "%~dp0hook-track.mjs"
  exit /b 0
)
echo {}
exit /b 0
