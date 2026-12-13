@echo off
setlocal

rem ============================================================
rem  Bangerlord - Steam Workshop publisher (kit v1)
rem  Double-click this file to upload the mod.
rem
rem  If your game is NOT installed in
rem  D:\Steam\steamapps\common\Mount & Blade II Bannerlord
rem  also edit the paths in WorkshopCreate.xml to match.
rem ============================================================

set "GAME=D:\Steam\steamapps\common\Mount & Blade II Bannerlord"

echo Bangerlord Workshop Kit v1
echo.

if not exist "%GAME%\bin\Win64_Shipping_Client\TaleWorlds.MountAndBlade.SteamWorkshop.exe" (
    echo [ERROR] Steam Workshop uploader not found in:
    echo   %GAME%\bin\Win64_Shipping_Client
    echo.
    echo Edit the GAME line in this file to match your game
    echo install folder, then run this file again.
    pause
    exit /b 1
)

if not exist "%GAME%\Modules\Bangerlord\SubModule.xml" (
    echo [ERROR] The mod is not installed at:
    echo   %GAME%\Modules\Bangerlord
    echo.
    echo Install the mod first, then run this file again.
    pause
    exit /b 1
)

copy /Y "%~dp0steam_workshop_image.jpg" "%GAME%\Modules\Bangerlord\steam_workshop_image.jpg" >nul

echo --- Config sent to the uploader ---
type "%~dp0WorkshopCreate.xml"
echo -----------------------------------
echo.
echo Uploading... Steam must be running and signed in.
echo.
"%GAME%\bin\Win64_Shipping_Client\TaleWorlds.MountAndBlade.SteamWorkshop.exe" "%~dp0WorkshopCreate.xml"
echo.
echo If no errors appeared above, the upload succeeded.
echo The Workshop item page URL contains your Item ID - save it
echo for future updates (see WorkshopUpdate.xml and Update-Workshop.bat).
pause
