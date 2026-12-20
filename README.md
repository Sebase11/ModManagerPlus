# Mod Manager+ for Sea Power

Mod Manager+ is a BepInEx plugin for *Sea Power: Naval Combat in the Missile Age*,
loaded by [Keel](https://steamcommunity.com/sharedfiles/filedetails/?id=3835527459).
It adds a grid and a compact list to the game's mod menu, with search, tag filters,
drag-and-drop load ordering, bulk selection, native presets with INI import/export,
and Workshop details and dependency downloads.

This repository contains the C# source, embedded assets and translations
for **ModManagerPlus.dll**. It is not a complete Workshop installation. Sea Power,
its decompiled code, third-party assemblies, user settings and caches are not included.

## Using Keel

Subscribe to Keel and run `KeelSetup.exe` once from its Workshop folder.
Enable both Keel and Mod Manager+ in Sea Power's Mods menu and restart the game.
Press **Ctrl+Shift+K** to check that Keel lists ModManagerPlus as running.
No separate Anchor Chain installation is needed.

For a manual upgrade, replace the previous DLL in the mod folder alongside its
assets and translations. Do not copy it to `BepInEx\plugins` or enable both
the local and Workshop copies.

**Accept** opens the game's confirmation dialog. Keel adds Reload and Restart
there. The startup version warning is now controlled in **Options → Keel**;
Mod Manager+ leaves the old `autoIgnoreCompatibilityWarnings` setting untouched
and no longer reads it.

## Build

Use Windows and the .NET SDK pinned in [global.json](global.json). The plugin
targets .NET Standard 2.1. The reference build uses Sea Power Steam build
`26712472`, BepInEx `5.4.23.2` and 0Harmony `2.9.0.0`. Neither the Keel nor
the Anchor Chain DLL is needed to compile.

From the repository root in PowerShell, set the path to your copy of Sea Power:

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Sea Power'
dotnet build .\ModManagerPlus\ModManagerPlus.csproj -c Release "-p:SeaPowerDir=$game" -p:RunLocalTargets=false
```

The project reads its dependencies from the following locations under the game
directory. If your installation differs, pass the corresponding MSBuild property
on the same command line, for example `"-p:BepInExCoreDir=D:\BepInEx\core"`.

| Property | Default relative path |
| --- | --- |
| `GameManagedDir` | `Sea Power_Data\Managed` |
| `BepInExCoreDir` | `BepInEx\core` |

The build produces the DLL, `_info.ini` and five `language_*/ui.ini` files.
It does not need a running game, a Steam login or write access to the game
directory.

## Source map

- [Plugin entry point](ModManagerPlus/Core/Plugin.cs) and [Harmony patches](ModManagerPlus/Patches)
- [Menu controller](ModManagerPlus/UI/ModMenuController.cs), [views and windows](ModManagerPlus/UI)
- [Load order and activation](ModManagerPlus/Services), [native profiles and INI exchange](ModManagerPlus/Presets)
- [Workshop integration](ModManagerPlus/Workshop) and [localization](ModManagerPlus/Localization)

No open-source license is granted by this repository.
