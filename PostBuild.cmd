set AppName=abc.smapi.gameloader
adb shell am force-stop %AppName%

if errorlevel 1 (
    echo ADB is not connected.
    exit /b 0
)

adb push "bin/ARM64/Release/net9.0/ImproveGame.dll" "/storage/emulated/0/Android/data/%AppName%/files/Mods/ImproveGame"
adb push "bin/ARM64/Release/net9.0/manifest.json" "/storage/emulated/0/Android/data/%AppName%/files/Mods/ImproveGame"

set "Activity="
for /f "skip=1 delims=" %%A in ('adb shell cmd package resolve-activity --brief %AppName% 2^>nul') do set "Activity=%%A"
if not defined Activity (
    echo Launcher activity not found for %AppName%.
    exit /b 0
)

adb shell am start -n %Activity% --ez "IsClickStartGame" true
if errorlevel 1 (
    echo Failed to launch %AppName%.
)
exit /b 0
