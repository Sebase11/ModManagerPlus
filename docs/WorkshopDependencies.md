# Dependencies in the mod-information window

Workshop mods show their directly declared required items below the author,
rating, and statistics in the left-hand scroll pane. Each row includes the name,
60 px thumbnail, and installation status. Clicking the name opens its Workshop
page. This is read-only: opening this window never subscribes, downloads,
activates, or disables anything. The existing dependency-download window remains
the place for those explicit actions.

`WorkshopInfoLoader` requests children using `SetReturnChildren` and
`GetQueryUGCChildren`. Zero/root IDs and duplicates are removed in declaration
order. Lists larger than 256 are rejected with a visible message, not reported
as empty. `WorkshopDependencyLoader` resolves all dependency names/preview URLs
in a single cancellable, 15-second-bounded details query without author/persona
lookups. Private/deleted items keep their Workshop-ID fallback and unavailable
metadata tooltip rather than disappearing. Native Steam query handles and
callbacks are released on completion/cancellation.

Installation status uses Sea Power's detected Workshop directories plus Steam's
`GetItemState`. Installed includes disabled items and does not mean enabled or
subscribed. Installed items with `NeedsUpdate` are labelled accordingly. Offline
items not detected by the game are unknown, not assumed missing. Status refreshes
once per second while this information window is open.

Resolved card thumbnails and the in-memory thumbnail cache are reused when
available; otherwise a validated preview URL is loaded on demand. Dependency
thumbnails share the bounded, two-request media pump with description images,
but visibility is measured against their own left-hand pixel-scroll viewport.
Decoded images have a 128x128 pixel budget and are released offscreen/at close.
Shared card-cache textures are not destroyed by the information window. Closing
cancels metadata and owned-image requests; late callbacks do not touch the UI.

Reference: [Steamworks ISteamUGC](https://partner.steamgames.com/doc/api/isteamugc).
Pure tests cover ID filtering/order/bounds and the expanded image-host policy;
the normal build/localization checks cover integration. Actual Steam callback
and Noesis rendering behaviour still need an in-game check: open a mod with
both installed and missing dependencies, scroll the left pane, change installed
state, and close during pending media. Confirm no subscriptions/downloads occur
just from opening the window.
