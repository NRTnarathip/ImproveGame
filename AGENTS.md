# AGENTS.md

## Project Overview

ImproveGame is a Stardew Valley Android mod (SMAPI 4.x mobile / Android ARM64).
It fixes and improves mobile/core game behavior, including mod language support
and HUD clock formatting based on the active `ModLanguage`.

- Target framework: `net9.0`
- Platform: `ARM64`
- Android launcher package: `abc.smapi.gameloader`
- Main entry point: `ModEntry.cs`
- Mod manifest: `manifest.json`

## Local Build Setup (Required)

This repository does **not** commit machine-specific paths. Before building, each
developer/agent must create a local gitignored file:

1. Copy `game.local.props.example` to `game.local.props`.
2. Set `GameSMAPIAndroidDir` to a flat reference folder (no `smapi-internal`
   subfolder) containing these 7 DLLs:
   - `Stardew Valley.dll` (renamed copy of `Assemblies-1.6.15.3\StardewValley.dll`)
   - `StardewValley.GameData.dll`
   - `MonoGame.Framework.dll`
   - `xTile.dll`
   - `StardewModdingAPI.dll`
   - `0Harmony.dll`
   - `SMAPI.Toolkit.CoreInterfaces.dll`

If `game.local.props` is missing or `GameSMAPIAndroidDir` is invalid, the build
fails with an explicit validation error. Do not add a desktop Steam fallback.

Build command:

```sh
dotnet build ImproveGame.csproj -c Release -p:Platform=ARM64 --nologo
```

Outputs go to `bin/ARM64/Release/net9.0/` (`ImproveGame.dll`, `manifest.json`,
`ImproveGame 2.0.2.zip`).

### ModBuildConfig Notes

`Pathoschild.Stardew.ModBuildConfig` 4.4.0 expects `smapi-internal\*` DLLs, but
this project uses a flat reference folder. The `UseFlatAndroidReferenceLayout`
target overrides the `HintPath` for `0Harmony` and `SMAPI.Toolkit.CoreInterfaces`
so they resolve from the root of `GameSMAPIAndroidDir`.

### Post-Build Deploy

`PostBuild.cmd` pushes the built DLL and `manifest.json` to the device and starts
the launcher. It runs only after a successful `Build` target (`AfterTargets="Build"`),
so failed builds do not trigger adb deploy/launch.

## Device Testing

### Prefer `mobile-mcp` over raw `adb`

The `mobile-mcp` MCP tools are available in this environment and are the
**preferred way** to interact with the Android device. Use them instead of raw
`adb` commands whenever possible.

Common mobile-mcp flow:

1. `mobile_list_available_devices` — discover connected local devices.
2. `mobile_launch_app` — launch `abc.smapi.gameloader` (pass `IsClickStartGame=true`
   as an argument when starting the game directly).
3. `mobile_take_screenshot` — inspect the game/title/language menu UI.
4. `mobile_list_elements_on_screen` — inspect accessible UI elements when available.
   Stardew Valley is rendered with OpenGL, so its UI often appears as a surface
   with no accessibility nodes; use screenshots plus coordinate taps.
5. `mobile_click_on_screen_at_coordinates` / `mobile_drag_on_screen` /
   `mobile_swipe_on_screen` — interact with menus and scrollbars.
6. `mobile_get_device_logs` — collect logcat output for the game/launcher process.

Use raw `adb` only as a fallback for low-level tasks that mobile-mcp cannot do
(e.g. shell file inspection on `/storage/emulated/0/...` or resolving the launcher
activity component). The device screen is landscape; coordinates must match the
physical screen resolution (currently `1080x2400` physical wm size, landscape
render `2400x1080`).

Do not hardcode the launcher activity hash. Resolve it dynamically:

```cmd
adb shell cmd package resolve-activity --brief abc.smapi.gameloader
```

SMAPI log file on device:

```text
/storage/emulated/0/Android/data/abc.smapi.gameloader/files/ErrorLogs/SMAPI-latest.txt
```

## Code Notes

- `ModLanguageMenuPatch.cs` patches mobile `LanguageSelectionMenu` to prepend
  `Data/AdditionalLanguages` entries as selectable language buttons at the top
  of the menu (before vanilla languages). Selecting
  a mod language saves `PreferredModLanguageId` to the mod's `config.json` and
  calls `LocalizedContentManager.SetModLanguage`; selecting a vanilla language
  clears the saved preference. On startup, `ModEntry` re-applies the saved mod
  language when `Data/AdditionalLanguages` is ready. Do **not** reintroduce
  forced auto-language switching on every launch.
- `DayTimeMoneyBoxClockFormat.cs` patches the HUD clock format when the active
  mod language defines `ClockTimeFormat` or `TimeFormat`; it uses
  `ClockTimeFormat` first and falls back to `TimeFormat`.
- `BasePatcher.cs` contains reflection/Harmony helper utilities.
- `Logger.cs` wraps SMAPI monitor logging.

## Git Rules

- Do not commit `game.local.props`, `bin/`, or `obj/` (ignored by git).
- Commit/push only when the user explicitly asks.
- If on the default branch and committing, create a branch first unless the user
  explicitly asks to commit on the current branch.
