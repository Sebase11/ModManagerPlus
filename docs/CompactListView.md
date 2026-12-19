# Compact list view

The bottom-left view strip switches between the card grid and split layout.
The two SVG icons use Sea Power red on charcoal, are rendered as native Noesis
paths, and have localized tooltips. A red underline marks the active view. Classic View remains
a separate header button.
The left pane lists the same filtered mods in actual load order, using 70 px
rows with 60 px thumbnails, origin/DLL badges, enable checkboxes and inline order
controls. Clicking a name or thumbnail selects a row. Its accent border marks
the selection. Context menus and preset actions remain available. Drag-and-drop
remains in the grid view; the list uses arrows and the inline position editor.

The right pane hosts the same ModInfoSession as Show More Info in the grid. Its
chrome stretches into the available space, without a dimmer, close button, drag
handler or stolen keyboard focus. The metadata column adapts to the pane width,
and its gallery uses 67% of the body-height budget instead of the popup's 52%.
Both preserve image proportions and keep the gallery height independent of
individual image aspect ratios. It retains
the gallery, BBCode description, author/contributors, statistics, dependencies,
and Workshop link. Local mods show their available local information.

The two layouts share filtering, thumbnail caching, checkboxes, load-order
controls, context menus and card reconciliation, but own separate visual trees.
Switching a row, hiding it by a filter, or leaving the mode closes its session
and releases/cancels owned media. Reordering/thumbnail refreshes do not recreate
the selected details. The selection can be restored when toggling back if that
mod is still visible.

The List View / Grid View icons save `listView=True` or `listView=False` in
the `[config]` section of `mm+_config.ini` next to the running mod DLL. This works
for local and Workshop copies. A missing file is created on the first option
change, and existing options are preserved. The default remains Grid View when
the key is absent. Restoring the preference on menu creation does not write it
again or build the hidden card grid first.

## Multiple selection

- Click a mod name or thumbnail to select only that mod.
- Ctrl-click toggles one row without changing the rest of the selection.
- Shift-click selects the inclusive range from the anchor in visible load order.
  Ctrl+Shift-click adds that range to the existing selection.
- Right-click a highlighted row and choose Selection → Enable selected or
  Disable selected. Right-clicking an unselected row selects only that row.
  Individual checkboxes still affect just their own mod. The right pane shows
  the primary selected mod.

Filtered-out and removed rows are dropped from the selection, and protected
entries can be inspected but never changed by a bulk action. The batch stages
the enabled/disabled entries for any active native preset and saves the entire
edit before changing live checkboxes. A failed save leaves live checkboxes alone.
The batch coalesces ModManager+'s card refresh instead of rebuilding after each
property change. Save the live mod load order with the usual Accept button.

Checks: build against the installed game assemblies, run Workshop and catalogue
regressions. In-game, toggle each view, select local and Workshop mods, scroll
the list and description independently, check keyboard selection, filters,
reorder/enable/preset actions, rapidly switch entries during media loads, and
reopen Classic View. Check narrow resolutions and each translated header label.
Test Ctrl/Shift selection, bulk enable/disable with and without a preset, filter
changes, protection of User Data/Base Game, and restart into both saved layouts.
Pure selection tests and isolated config/preset fixtures cover the data paths;
they do not exercise live Noesis keyboard events or rendering.
