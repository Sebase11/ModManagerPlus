# Mod Manager+ for Sea Power

Mod Manager+ is an Anchor Chain plugin for *Sea Power: Naval Combat in the Missile Age*.
It adds a grid and a compact list to the game's mod menu, with search, tag filters,
drag-and-drop load ordering, bulk selection, native presets with INI import/export,
and Workshop details and dependency downloads.

This repository contains the C# source, embedded assets, translations and tests
for **ModManagerPlus.dll**. It is not a complete Workshop installation. Sea Power,
its decompiled code, third-party assemblies, user settings and caches are not included.

## Build

Use Windows and the .NET SDK pinned in [global.json](global.json). The plugin
targets .NET Standard 2.1. The initial reference build used Sea Power Steam build
`26712472`, Anchor Chain `1.1.0.0`, BepInEx `5.4.23.2` and 0Harmony `2.9.0.0`.
Use matching assemblies when comparing hashes.

From the repository root in PowerShell, set the path to your copy of Sea Power:

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Sea Power'
dotnet build .\ModManagerPlus\ModManagerPlus.csproj -c Release "-p:SeaPowerDir=$game" -p:RunLocalTargets=false
Get-FileHash .\ModManagerPlus\bin\Release\netstandard2.1\ModManagerPlus.dll -Algorithm SHA256
```

The project reads its dependencies from the following locations under the game
directory. If your installation differs, pass the corresponding MSBuild property
on the same command line, for example `"-p:AnchorChainDll=D:\Mods\AnchorChain.dll"`.

| Property | Default relative path |
| --- | --- |
| `GameManagedDir` | `Sea Power_Data\Managed` |
| `BepInExCoreDir` | `BepInEx\core` |
| `AnchorChainDll` | `Sea Power_Data\StreamingAssets\SeaPowerModdingBridge\AnchorChain.dll` |

The build produces the DLL and five `language_*/ui.ini` files. It does not need
a running game, a Steam login or write access to the game directory.

## Verifying a release

Check out the exact source commit used for the release, use the matching SDK and
dependencies, and run the Release command above. Compare its SHA-256 with the
DLL in the downloaded mod. A Debug build or an older development build can have
a different hash even when the code is the same. The release configuration omits
machine-specific debug paths and Git metadata.

## Tests

The tests use stand-ins for the game and Steam APIs. The two .NET 9 projects
also require the .NET 9 runtime. The default checks do not modify game settings
or subscribe to Workshop items.

```powershell
dotnet run --project tests/WorkshopInfoChecks
dotnet run --project tests/NativePresetStoreChecks
dotnet run --project tests/LocalizationChecks
```

## Source map

- [Plugin entry point](ModManagerPlus/Core/Plugin.cs) and [Harmony patches](ModManagerPlus/Patches)
- [Menu controller](ModManagerPlus/UI/ModMenuController.cs), [views and windows](ModManagerPlus/UI)
- [Load order and activation](ModManagerPlus/Services), [native profiles and INI exchange](ModManagerPlus/Presets)
- [Workshop integration](ModManagerPlus/Workshop), [localization](ModManagerPlus/Localization) and [feature notes](docs)

The source is published for inspection and build verification. No open-source
license is granted by this repository.
