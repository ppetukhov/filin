@echo off
setlocal EnableExtensions

pushd "%~dp0..\.." >nul

set "SOLUTION=Filin.slnx"
set "FIRST=%~1"

if defined FIRST (
  if not "%FIRST:~0,1%"=="-" (
    set "SOLUTION=%FIRST%"
    shift
  )
)

set "REST="
:collect_args
if "%~1"=="" goto run
set "REST=%REST% %1"
shift
goto collect_args

:run
dotnet run --project "eng\Release.Automation\src\Release.Automation.csproj" -c Release --no-launch-profile -- --root . --solution "%SOLUTION%"%REST%
set "RESULT=%ERRORLEVEL%"
popd >nul
exit /b %RESULT%
