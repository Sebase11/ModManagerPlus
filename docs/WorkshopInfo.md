# Mod information popup

Right-click a card and choose **Show More Info…**. The popup uses the existing
`CreatePopupWindow` shell (native-game colours, draggable title bar, close button,
and bottom-right actions). Escape also closes it.

The thumbnail is reused from the card/thumbnail cache. Workshop details are queried
only when the window opens and cached in memory for five minutes, up to 32 items.
Additional previews appear in a previous/next gallery; only the selected image is
downloaded. Video/Sketchfab previews open externally when their caption is clicked.

Steam supplies the Workshop owner, subscriber count, unique page visitors, positive
and negative votes, and Bayesian score. Stars display that score multiplied by five,
with fractional fills; the tooltip explains this conversion. This is not a scraped
copy of the website's star-threshold algorithm. Missing statistics show unavailable;
items without votes show No ratings yet. The author link represents the Workshop
owner, not an inferred list of collaborators. Local mods retain their local
description/thumbnail and do not invent Steam statistics.

The thumbnail is almost full-width in its column. The gallery is top-aligned and
sized independently of image aspect ratio, with a height budget of approximately half the body;
the description fills the remaining space. Previous/next arrows overlay the left and
right edges of the image. There are no generated image-opening buttons or links. Images retain
their aspect ratio rather than being cropped. Stars and description/profile links use
Sea Power red. The author's Steam avatar appears beside their name. A native
Contributors dropdown loads the public Workshop page's Created by list on first open,
excludes the owner, and shows clickable contributor names with avatars. Unavailable
or changed page markup produces a visible fallback, not a fabricated empty list.
Contributor lists are cached for five minutes. Public-page requests prefer Steam's
native HTTP transport (verified TLS, 15-second
timeout), with Unity HTTP as a fallback and one retry for transient Unity failures.
Pages are limited to 2 MiB, decoded as UTF-8, and never executed. Creator class
matching scans opening tags rather than running a backtracking expression over the
whole page. Transport/status and parsing failures are recorded in the game log;
the dropdown offers Retry loading contributors and Open Workshop on failure.
Up to three avatars load in parallel. The client actively requests missing large
avatars, then falls back to the public
Workshop avatar URL after a short wait. The owner fallback can fetch the Created by
list even if the dropdown has not been opened. Avatar textures and requests are
released/cancelled with the popup.

Descriptions are parsed as Steam BBCode, never as XAML/HTML. Supported formatting:
headings, bold, italic, underline, strike-through, links, lists, numbered lists,
quotes, code, no-parse, spoilers, rules, tables, images, and YouTube preview links.
Spoilers remain hidden until clicked. Unknown tags remain literal. Videos and
animated/unsupported image formats are opened externally, not embedded.

Automatic image downloads accept Steam image hosts and direct `i.imgur.com` images
over HTTPS. Redirect targets are validated individually (up to three redirects).
Transient network/408/429/5xx failures are retried up to twice, with backoff and a
25-second timeout per attempt. Downloads remain capped at 12 MiB; PNG/JPEG headers
are inspected before decoding. Safe source dimensions (up to 8192 pixels per axis,
16 megapixels total) are resized to the display budget instead of simply rejected.
An in-memory LRU cache retains at most 16 MiB of encoded media for the current game
session; cached bytes never own the popup's native texture. Existing mod-card disk
thumbnail caching is unchanged.

The gallery retains one owned texture. Description images load near the scroll
viewport, two at a time, with no six-image cutoff. Their output is limited to one
megapixel; native textures outside the viewport buffer are released and decoded
from cached bytes when revisited. Failed descriptions expose click-to-retry status.
Gallery output is limited to eight megapixels and 4096 pixels per axis. Unsupported
formats (including animated GIF) or hosts show an error without a browser shortcut. Closing/unloading
cancels outstanding requests and detaches/destroys popup-owned textures; shared card
thumbnails are not destroyed.

## Checks

Run `dotnet run --project tests/WorkshopInfoChecks/WorkshopInfoChecks.csproj` for
parser/link/header tests and malformed-input fuzz cases. See the [build instructions](../README.md#build)
for compiling the plugin against the installed game.

Manual in-game checks still required: Workshop item with multiple previews and rich
description; rapid next/previous and close/reopen; missing/private item; offline
Steam; local mod; drag title bar; Escape/X/Close; long description scrolling; and
profile/Workshop/media links.

References: [Steam UGC API](https://partner.steamgames.com/doc/api/isteamugc),
[Steam text formatting](https://steamcommunity.com/comment/Announcement/formattinghelp).
