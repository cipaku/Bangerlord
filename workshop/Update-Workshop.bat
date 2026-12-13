@echo off
setlocal

rem ============================================================
rem  Bangerlord - Steam Workshop updater (kit v1)
rem  Use this AFTER the first publish succeeded.
rem
rem  1. Open WorkshopUpdate.xml in Notepad and replace
rem     PASTE_YOUR_ITEM_ID_HERE with your Workshop item's ID
rem     (the number in the item page URL, ?id=1234567890).
rem  2. Make sure the mod files in Modules\Bangerlord are
rem     the new version you want to upload.
rem  3. Double-click this file.
rem ============================================================

set "GAME=D:\Steam\steamapps\common\Mount & Blade II Bannerlord"

echo Bangerlord Workshop Kit v1
echo.

findstr /C:"PASTE_YOUR_ITEM_ID_HERE" "%~dp0WorkshopUpdate.xml" >nul
if not errorlevel 1 (
    echo [ERROR] Open WorkshopUpdate.xml in Notepad and replace
    echo PASTE_YOUR_ITEM_ID_HERE with your Workshop item's ID first.
    pause
    exit /b 1
)

if not exist "%GAME%\bin\Win64_Shipping_Client\TaleWorlds.MountAndBlade.SteamWorkshop.exe" (
    echo [ERROR] Steam Workshop uploader not found in:
    echo   %GAME%\bin\Win64_Shipping_Client
    echo Edit the GAME line in this file to match your game
    echo install folder, then run this file again.
    pause
    exit /b 1
)

echo --- Config sent to the uploader ---
type "%~dp0WorkshopUpdate.xml"
echo -----------------------------------
echo.
echo Updating... Steam must be running and signed in.
echo.
"%GAME%\bin\Win64_Shipping_Client\TaleWorlds.MountAndBlade.SteamWorkshop.exe" "%~dp0WorkshopUpdate.xml"
echo.
echo If no errors appeared above, the update succeeded.
pause
