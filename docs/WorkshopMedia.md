# Workshop description images and gallery transitions

Description media loading now measures a reserved Border frame, not an empty
Noesis Image's source-dependent layout. The description ScrollViewer explicitly
uses pixel scrolling, so viewport comparisons do not mix item counts with pixels.
A cancellable, real-time 120 ms pump supplements layout/scroll notifications and
also advances the queue after synchronous image-cache callbacks. It runs only
while the information window is open.

Only visible/nearby frames are downloaded (220 px prefetch margin). At most two
requests are active, and at most two are started per pass even on cache hits.
Scrolling far away cancels an unfinished request or releases a decoded texture;
encoded bytes remain in the existing bounded cache. Each frame owns one request
instead of accumulating completed requests in a session-wide list. Generation
checks prevent late callbacks touching replaced descriptions or closed windows.
Failed downloads/displays show a localized, clickable retry status.
Generated image-opening links have been removed from description images, including
images inside tables, links, and spoilers. Gallery images also have no external
opening action. Image error messages no longer suggest a removed action. Authored
description hyperlinks, profile links, video previews, and the Workshop-page
button are unchanged.

Both `[img]URL[/img]` and `[img=URL][/img]` are supported, including quoted and
HTML-escaped URLs. Image URLs still pass the trusted-host and redirect checks.
The HTTP Accept header prefers PNG/JPEG, which Unity can decode. This change does
not add GIF/WebP/AVIF decoding or permit arbitrary external image hosts.

Additional direct-image CDNs are now allowed: ImgBB (`i.ibb.co`, `image.ibb.co`),
Postimages (`i.postimg.cc`), Discord (`cdn.discordapp.com`, `media.discordapp.net`),
Imgbox (`images2.imgbox.com`, `thumbs2.imgbox.com`), Flickr (`live.staticflickr.com`),
and Wikimedia (`upload.wikimedia.org`). These hosts match exactly, not arbitrary
subdomains. Nonstandard ports and credentials are rejected, HTTP is upgraded to
HTTPS, and every redirect is checked again. Gallery/viewer pages are not scraped.
The existing PNG/JPEG header validation, dimension/byte caps, timeout/retry policy,
and bounded cache still apply. Expired signed links (such as Discord attachments)
must be replaced by the uploader; adding a host cannot renew expired URLs.

The main gallery keeps its old picture visible while the next one downloads.
After success it crossfades and slides 18 px in the navigation direction over
180 ms, using real-time elapsed time so paused gameplay does not freeze it.
The viewport clips the transition. Outgoing textures remain alive until the
fade ends, then are released. Fast navigation cancels the previous transition
and request; closing the window stops both media and animation coroutines.

The gallery viewport height is determined only by the window height (52% of its
body-height allowance, minimum 120 px), not image dimensions or aspect ratio.
Uniform scaling keeps pictures undistorted, top-aligned inside this stable panel;
wide images can leave empty space underneath. The description boundary does not
move when changing images, including video previews. No-gallery windows still
collapse the unused gallery.

Decoded images are converted once to premultiplied alpha before creating a
Noesis TextureSource, as required by the [Noesis image documentation](https://www.noesisengine.com/docs/Gui.Core.ImagesTutorial.html).
The alpha channel is unchanged; only RGB is multiplied by alpha. Completely
transparent pixels therefore contribute no hidden colour, while opaque pixels
are unchanged. This covers description/gallery images, avatars, Workshop
thumbnails (disk-cache and download paths), and the Anchor Chain badge.
Encoded cache bytes stay straight-alpha, so reloading does not multiply alpha
twice. This does not remove backgrounds that are actually opaque in the source.

## Contributor dropdown reveal

The contributor flyout uses the native Noesis Popup fade preset, configured on
its own menu template popup with `AllowsTransparency=true`. The template is
prepared at load and before mouse/keyboard opening, so the first reveal and
cached-list reopens receive the animation, not just the second opening. A bounded
visual-tree search within this MenuItem accommodates differently named theme
popups. No other menus or the contributor button itself are animated, and no
per-frame coroutine or image reload is introduced. The existing native menu
keeps keyboard, outside-click, and profile-link behaviour and owns animation
interruption on close. See [Noesis popup animations](https://www.noesisengine.com/docs/4.0/Gui.Studio.Documentation_Element_Popup.html).

Verify in-game: first loading/error state, loaded rows with avatars, reopen from
cache, keyboard opening, and rapid close/reopen. The build confirms the installed
Noesis API is available; automated tests do not render the game's theme template.

## Checks and remaining manual verification

Pure tests cover both BBCode URL forms, escaping, host-policy enforcement,
reserved-frame viewport decisions, and transition timing. Localization and native
preset regression suites remain in use. A live check of Nordic Navy's public
Workshop page successfully downloaded a description PNG from i.imgur.com
(512x135) and a Steam avatar. That validates public media accessibility, not
Unity's HTTP transport or Noesis rendering.

In-game checks still required: open information, scroll to description images,
reveal image-containing spoilers, retry a failed image, navigate gallery arrows
rapidly, and close during an active download/fade. Confirm that media appears,
transitions are smooth, and the game log has no media callback errors.
Also switch between portrait/wide pictures and check that panel height remains
stable. Test transparent and semi-transparent PNGs on first load and after
scrolling away/back or reopening the window. Pure alpha tests cover every byte
channel/opacity combination, but cannot verify GPU resizing or native blending.
