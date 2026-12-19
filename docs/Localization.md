# UI localization

ModManagerPlus now uses Sea Power's `LanguageResourceHandler.getText` and its
current language, including the game's English fallback and active-mod load-order
priority. It does not scan Steam/StreamingAssets paths for translations or change
the game's existing strings. All mod-owned entries are in `[ModManagerPlus]`.

## Files and translation

The English catalogue is `ModManagerPlus/language_en/ui.ini`. Ship all five
`language_<code>` directories beside the DLL in the mod root, including Workshop builds.
Sea Power discovers all UI INI files inside active mods' `language_<code>` folders.
Do not put this file directly in the mod root or overwrite the base game's files.

The supplied catalogues share a complete set of UI entries, with context-specific
wording for mod profiles, dependencies, and naval filter tags:

| Folder | Language |
|---|---|
| `language_en/ui.ini` | English |
| `language_de/ui.ini` | German |
| `language_cn/ui.ini` | Simplified Chinese (native code `cn`, not `zh`) |
| `language_fr/ui.ini` | French |
| `language_es/ui.ini` | Spanish |

Each file starts with the native modifier directive **before** any INI section:

```ini
#!extend language_de/ui.ini
[ModManagerPlus]
Close=Schließen
```

This registers additional entries for the same relative `ui.ini` path across
active mod roots, using `IniHandler.ScanForModifierFiles` and its normal load-order
rules. The extension file itself is excluded when opening its own path, so it
does not recursively extend itself. All entries stay in `[ModManagerPlus]`; no
`[Generic]` or other base-game UI labels are replaced. A same-filename file without
the directive is not a substitute for the native extension mechanism. Do not
copy these files into `original`.

To supply another language, copy to `language_<code>/ui.ini`, change the directive
to that exact relative path, keep the section and keys, and translate values.
Other translation mods can extend our section using the same directive, filename,
and normal native load-order priority. English remains the game's fallback and
the embedded last-resort fallback. The old `language_en/language_en.ini` must no
longer be shipped; installation archives it as a non-INI backup to avoid duplicate
catalogues with unspecified enumeration order.

```ini
[ModManagerPlus]
Close=Schließen
PresetDetailTitle={0}  ({1} Mods)
TagShip=Schiff
```

Numbered placeholders must remain valid but can be reordered. For example,
`PresetDetailTitle={1} Mods — {0}` moves the count before the preset name. Singular
and plural download messages have separate complete templates, not translated
English word fragments. Invalid format strings fall back to English instead of
breaking a window or a download callback.

The native INI reader trims whitespace and treats `#`, `;`, and `//` as comments.
Use these escapes where necessary; the UI adapter decodes them after native lookup:

| Escape | Display |
|---|---|
| `\n` / `\r` | Newline / carriage return |
| `\u0020` | A boundary space that must survive trimming |
| `\u0023` | `#` |
| `\u003B` | `;` |
| `\u002F` | `/` (including URLs or `//`) |
| `\u003D` | `=` (avoids trimming around an embedded equals sign) |
| `\u005C` | Literal backslash |

For example: `LoadOrder=Load order \u0023{0}` displays `Load order #3` for slot 3.
Save files as UTF-8. Restart the game after adding/editing translation files so its
native language cache is rebuilt. The adapter refreshes its text snapshot when
the game raises `LanguageChanged`; existing static controls are translated when
created, so reopen the mod menu/popups after changing language.

## Coverage and safety

Main controls, search label, options, filters, right-click menus, presets, input
prompts, native Windows file-dialog captions/filter description,
dependency download/activation messages, Workshop information, BBCode helper
labels, tooltips, and user-facing preset validation errors use the catalogue.
User/mod names, author names, Workshop descriptions, file paths, assembly names,
Steam URLs, BBCode tokens, plugin identifiers, INI keys, and diagnostic logs are
not translated. The Windows filter's NUL delimiters and `*.ini` pattern stay code.

Workshop filter labels use `Tag...` entries but retain the original English tag
IDs internally. Filtering, search comparisons, preset identities, reflection type
names, and Steam's `[unknown]` sentinel are unaffected by localization.

`GameLocalization` collects native translations on the Unity/UI thread.
`UiText` publishes an immutable snapshot for background metadata work. It also
embeds this same English INI as a last-resort fallback when the native dictionary
is not initialized or the mod's resource files are missing/disabled. This does not
inject keys into or modify the game's language dictionary.

The [release build](../README.md#build) embeds English and copies all five external
catalogues into the build output. Deploy them alongside the DLL.

## Verification

`tests/LocalizationChecks` checks all catalogue keys/format arguments, native-style
INI parsing (including escaping), complete key/placeholder coverage in all five
languages, native extension targets and isolation from base-game UI sections,
native adapter precedence, missing/blank/broken
translations, language-change notifications, replacement-handler unsubscription,
background lookup safety, unchanged tag/search behavior, and nonlocalized identity
comparisons. The adapter uses test-only native API stand-ins: these checks do not
confirm in-game layout, native file discovery, or rendering. Translation length
and Chinese font rendering still require an in-game check. Existing Workshop
and native preset lifecycle tests are retained.
