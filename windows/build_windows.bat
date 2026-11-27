@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

cd /d "%~dp0"
if not exist "dist" mkdir "dist"

set "CSC="
if exist "%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" (
    set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
) else if exist "%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe" (
    set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)

if defined CSC (
    echo [BongoCat] Using built-in Windows C# compiler: %CSC%
    "%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /utf8output ^
        /win32manifest:app.manifest ^
        /out:dist\BongoCat.exe ^
        /reference:System.dll ^
        /reference:System.Core.dll ^
        /reference:System.Drawing.dll ^
        /reference:System.Windows.Forms.dll ^
        src\Program.cs ^
        src\Models\CatBreed.cs ^
        src\Models\DeskMode.cs ^
        src\Models\AppSettings.cs ^
        src\Services\SoundSynth.cs ^
        src\Services\AnimationEngine.cs ^
        src\Services\GlobalInputHook.cs ^
        src\Rendering\CatRenderer.cs ^
        src\UI\NativeMethods.cs ^
        src\UI\FloatingCatForm.cs ^
        src\UI\TrayController.cs ^
        src\UI\SettingsForm.cs

    if errorlevel 1 (
        echo [ERROR] Compilation failed!
        pause
        exit /b 1
    )

    echo.
    echo [SUCCESS] Built standalone Windows app: %~dp0dist\BongoCat.exe
    echo Launching BongoCat.exe...
    start "" "%~dp0dist\BongoCat.exe"
    exit /b 0
)

where dotnet >nul 2>nul
if %errorlevel%==0 (
    echo [BongoCat] Building with .NET SDK...
    dotnet publish BongoCatWin.csproj -c Release -o dist
    if errorlevel 1 (
        echo [ERROR] dotnet publish failed!
        pause
        exit /b 1
    )
    echo [SUCCESS] Built in %~dp0dist\BongoCat.exe
    start "" "%~dp0dist\BongoCat.exe"
    exit /b 0
)

echo [ERROR] Neither Windows .NET Framework csc.exe nor dotnet SDK was found.
pause
exit /b 1
