# Inline load-order editing

The number between each card's arrows is a native Noesis TextBox, not a popup
button. Click or Tab into it to select the number, type a complete position,
then press Enter or move focus away to commit. Escape restores the current
position. Empty, non-integer, and overflowing input is discarded. Valid integer
positions are clamped to the first/last editable mod. User Data and Base Game
keep disabled, read-only fields and cannot be moved.

`ModLoadOrderInput.cs` owns focus/key handlers and calls the existing
`MoveDirectoryToLoadOrder` path only for a changed valid position. It does not
reorder on TextChanged or show any text-input popup. Enter/Escape are handled
before bubbling to the surrounding menu. A reentrancy guard prevents duplicate
commits during focus changes; a no-op does not repopulate the card grid.

`ModCardView.OrderInput` retains the control. Ordinary thumbnail/status refreshes
do not replace text while it has keyboard focus, so asynchronous updates do not
erase a partially typed number. Dragging continues to exclude the control
column. Other text-input popups, including preset names, are unchanged.

Pure input tests cover clamping, empty/invalid/pasted input, overflow, and empty
or single-entry lists. Build/localization tests cover API and catalogue changes.
Manual checks still needed: first-click/Tab selection, two-digit typing, Enter,
click-away, Escape, refresh while editing, filtering, protected cards, arrow
clicks, and editing/reordering while thumbnails are loading. Automated tests do
not render Noesis or simulate native focus events.
