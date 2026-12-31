# Artwork and credits

The three creation buttons use vector illustrations drawn by [BoardIllustration](../Assets/Orbit/Runtime/BoardIllustration.cs) with Unity's Painter2D. They do not need a photo library.

The [app icon source](../Tools/Artwork/app-icon.cjs) draws the folded note and orbit from the same shapes for both platforms. Run `node Tools/Artwork/app-icon.cjs` with `@resvg/resvg-js` 2.6.2 to export the desktop badge and the two adaptive Android layers to `Assets/Orbit/Brand`. Unity already references the images in Player Settings.

Personal routines get a colored planet with their initials, drawn locally from the title. Six optional illustrations and the glass surface are drawn in [Tools/Artwork](../Tools/Artwork). The PNG files in `Assets/Orbit/Resources/Artwork` are ready to use in Unity. To change one, edit its SVG, make `@resvg/resvg-js` version 2.6.2 available to Node and run `node Tools/Artwork/render.cjs` at the repository root. Building the app requires neither Node nor a network connection for the artwork.

The three printed targets come from `node Tools/Artwork/tags.cjs`. After changing one, run **Orbit → Refresh tracking cards** in Unity and regenerate both A4 sheets with `python Tools/Artwork/print_cards.py` and ReportLab. The reference images and the printouts must match in content and width. Each target is 600 pixels square and 80 mm across.

Run `python Tools/Artwork/check_cards.py` with Pillow and pypdf installed to compare the decoded RGB pixels of both PDFs to the project's textures. This also checks the page size, placement order, orientation and dimensions. Print at actual size and measure the 50 mm line on the sheet to catch printer scaling.

The scene uses the 2K HDR panoramas [Lakeside Night](https://polyhaven.com/a/lakeside_night) and [Lakeside Dawn](https://polyhaven.com/a/lakeside_dawn) from Poly Haven, photographed by Greg Zaal and processed by Jarod Guest. Both are published under [CC0](https://polyhaven.com/license). The Lake shader handles projection, exposure and colour.

The interface uses the static Medium and SemiBold faces of [Inter 4.1](https://github.com/rsms/inter/releases/tag/v4.1). The [SIL Open Font License](Inter-OFL.txt) is included in this repository. The developer view uses JetBrains Mono under its own Open Font License.
