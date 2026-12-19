# Native Sea Power preset integration

The existing ModManagerPlus preset window now reads and edits Sea Power's native
load-order profiles. Native presets and ModManagerPlus presets share one store:
`usersettings.ini` under the game's `Application.persistentDataPath` (normally
`%USERPROFILE%\AppData\LocalLow\Triassic Games\Sea Power`). The classic game's
profile list is refreshed after changes made by ModManagerPlus.

Listing, applying and deleting use `FileManager.GetLoadOrderProfileNames`,
`ApplyLoadOrderProfile` and `DeleteLoadOrderProfile`. Editing arbitrary presets
uses the game's uncached `IniHandler` and its native profile format, rather than
temporarily changing the current selection to call SaveLoadOrderProfile. Settings
are read back to verify the write, since the native serializer can log failures
without throwing. Saving or importing does not activate the preset.

The visible preset list still shows enabled mods with thumbnails. Disabled mods
are retained separately so their load-order positions survive native round trips.
Local mods are matched by directory name, not their translated display name;
Workshop mods are matched by Steam ID. Missing Workshop entries remain in the
profile for when the mod becomes installed. Applying uses the native matching and
ordering behaviour, skips missing entries, and retains the protected User Data
and base-game rows. Applying does not automatically rewrite a profile to the
shorter installed order. Accept still applies the game's normal load-order save.

## Import and export

The existing Import and Export buttons use Windows file dialogs. An exported
standalone `.ini` contains a native profile section, not graphics, key bindings,
or other user settings:

```ini
[LoadOrderProfile_My Fleet]
NumberOfModFiles=2
Mod1Directory=3642656500,True,3642656500
Mod1Name=Nordic Navy
Mod2Directory=MyLocalMod,False,0
Mod2Name=My local mod
```

The game uses each ModNDirectory row for directory, enabled flag and Workshop ID;
its position is the load order. ModNName is optional ModManagerPlus display
metadata that the native loader ignores. Export refuses to overwrite the live
`usersettings.ini` with a one-profile file.

Import accepts this format, multiple native sections in one INI, and the older
`[Preset]`/`[ModN]` ModManagerPlus format with explicit LoadOrder attributes.
Unchanged repeat imports are skipped. Name collisions get `(Imported)` suffixes
without overwriting existing profiles. Unsafe names, missing rows, duplicates,
bad counts and invalid IDs/flags are rejected. Importing does not download mods.

## Existing presets and backups

On opening the preset window, existing `mod_presets/*_modPreset.ini` files beside
the mod DLL are migrated to native profiles. Their originals are not deleted.
Conflicts get `(Legacy)` suffixes; a persistent migration marker prevents a
deleted migrated preset from being recreated on the next refresh/restart.
Legacy missing local entries fall back to their stored name as a directory when
there is no installed mod that can supply the real folder name.

Before the first settings mutation in a game session, ModManagerPlus copies the
settings file to `usersettings.ini.ModManagerPlus-presets.bak`. Later mutations
in that session retain that backup. Rename writes and verifies the replacement
before deleting the old native profile. Never restore a backup while the game is
running; restoring the entire file also restores unrelated settings from it.

## Verification

- `tests/WorkshopInfoChecks`: pure native/legacy format checks, order-gap and
  missing-mod handling, invalid-input tests and round trips.
- `tests/NativePresetStoreChecks`: adapter save/import/export/rename/delete,
  collisions, migration/deletion markers, protected-row exclusion, backups and
  silent serializer failure. Uses test-only game API stand-ins and isolated
  files, not the actual Unity serializer or UI.
- [Release build](../README.md#build): compile against the installed game assemblies.

Manual game checks remain necessary: profiles visible in both views; activation
with disabled/missing mods; protected rows; creation, rename and deletion;
INI import/export; load-order changes and restart persistence. The real game's
settings have only been inspected read-only during development; migration runs
when the updated mod opens the preset window.
