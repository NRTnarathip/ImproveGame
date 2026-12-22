set AppName=abc.smapi.gameloader
adb shell am force-stop %AppName%

if errorlevel 1 (
    echo ADB is not connected.
    exit /b 0
)

adb push "bin/ARM64/Release/net9.0/ImproveGame.dll" "/storage/emulated/0/Android/data/%AppName%/files/Mods/ImproveGame"
if errorlevel 1 (
    echo Failed to push ImproveGame.dll.
    exit /b 0
)
adb push "bin/ARM64/Release/net9.0/manifest.json" "/storage/emulated/0/Android/data/%AppName%/files/Mods/ImproveGame"
if errorlevel 1 (
    echo Failed to push manifest.json.
    exit /b 0
)

set "Activity="
for /f "delims=" %%A in ('adb shell cmd package resolve-activity --brief %AppName% 2^>nul ^| findstr "/"') do set "Activity=%%A"
if not defined Activity (
    echo Launcher activity not found for %AppName%.
    exit /b 0
)

adb shell am start -n %Activity% --ez "IsClickStartGame" true
if errorlevel 1 (
    echo Failed to launch %AppName%.
)
exit /b 0
