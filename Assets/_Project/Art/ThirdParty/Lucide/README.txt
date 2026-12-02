Lucide UI icons 0.468.0
Official project: https://lucide.dev
License: ISC, with the bundled Feather attribution. See LICENSE.txt.

The unmodified SVG source files and per-file download URLs / SHA-256 hashes
are retained here. Runtime sprites live in Resources/Interface. They were
rasterized at 96 px with @resvg/resvg-js 2.6.2, replacing currentColor with
white so Unity can tint the icons. InterfaceAssetImporter imports the PNGs
as uncompressed, bilinear sprites without mipmaps.

InterfaceSkin uses these assets for settings, story subtitles, ending
playback, the result card and the retrospective gallery. Rounded panels,
dividers and layout are native Unity UI geometry; no extra runtime package
is required. The license also ships in StreamingAssets/Lucide-Attribution.txt.
