@echo off
setlocal EnableExtensions

call "%~dp0eng\scripts\build.cmd" %*
exit /b %ERRORLEVEL%
