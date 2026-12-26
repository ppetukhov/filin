@echo off
setlocal EnableExtensions

set "SCRIPT_DIR=%~dp0"
set "SCRIPT_NAME=%~n0.sh"
set "BASH_EXE="

for %%P in (
    "%ProgramFiles%\Git\bin\bash.exe"
    "%ProgramFiles(x86)%\Git\bin\bash.exe"
    "%LocalAppData%\Programs\Git\bin\bash.exe"
) do (
    if not defined BASH_EXE if exist "%%~P" set "BASH_EXE=%%~P"
)

if not defined BASH_EXE (
    for /f "delims=" %%G in ('where git 2^>nul') do (
        if not defined BASH_EXE if exist "%%~dpG..\bin\bash.exe" set "BASH_EXE=%%~dpG..\bin\bash.exe"
    )
)

if not defined BASH_EXE (
    echo Error: Git Bash is required to run this script. Install Git for Windows or run the .sh file from Git Bash or WSL. 1>&2
    exit /b 1
)

"%BASH_EXE%" "%SCRIPT_DIR%%SCRIPT_NAME%" %*
exit /b %ERRORLEVEL%
