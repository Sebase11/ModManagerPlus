# Anchor Chain card badge

The supplied logo is converted to a transparent PNG, preserving its crop, red
colour and aspect ratio. `ac-chain-logo-red-cropped.png` is embedded in the DLL;
the SVG is retained only as the source artwork and is not used at runtime.
`AnchorChainBadge` decodes the PNG once into a shared resident Unity texture,
with a separate Noesis image wrapper per card. No external image file is needed.

The badge occupies the bottom-right corner of a mod card and its drag preview.
The description reserves a narrow gutter only when the badge is visible. Cached
cards refresh its visibility from `SearchDirectory.IsDllMod`; the game's existing
collection notifications also cover asynchronous Workshop dependency results.

Classification comes exclusively from Sea Power. In the inspected game build,
`ModMenuViewModel` sets IsDllMod when Workshop dependencies include Anchor Chain
but not SeaLifter. This is the native DLL-mod indicator, not proof from scanning
the mod folder for DLLs. ModManagerPlus does not add its own detection rules.
`DllFrameworkMissing` supplies an additional warning in the badge tooltip.

Check both grid and list views against the native mod menu. In the grid, also
check the dragged card and verify the tooltip when the framework is missing.
