
# Improve Game Stardew Valley Mobile

In this mod it will Improve & Patch & Fix Bug Core Game System
## Features

- Support Mod Language

## Local Build Setup

This project requires local Android game + SMAPI reference assemblies before building.

1. Create a flat merged reference folder containing:
   - `Stardew Valley.dll` (copy of `Assemblies-1.6.15.3\StardewValley.dll`, renamed)
   - `StardewValley.GameData.dll`, `MonoGame.Framework.dll`, `xTile.dll` (from `Assemblies-1.6.15.3`)
   - `StardewModdingAPI.dll`, `0Harmony.dll`, `SMAPI.Toolkit.CoreInterfaces.dll`
     (from `SMAPI-Android-1.6\src\SMAPI\bin\ARM64\Android`)
2. Copy `game.local.props.example` to `game.local.props` (gitignored) and set `GameSMAPIAndroidDir` to that folder.
3. Build with:
   ```sh
   dotnet build ImproveGame.csproj -c Release -p:Platform=ARM64
   ```
