# Bird.exe character assets

Original AI-assisted character artwork created with the built-in image_gen tool on November 25, 2026. The four deliverables are one crow pose and three consistent black-crowned night heron poses.

## Game sprites

| File | Size | Pose |
| --- | --- | --- |
| `crow.png` | 96 × 96 | Proud, curious crow |
| `night-heron-rest.png` | 96 × 96 | Retracted-neck bird dumpling |
| `night-heron-curious.png` | 96 × 96 | Partially extended neck |
| `night-heron-tall.png` | 96 × 96 | Comically extended neck |
| `night-heron-poses.png` | 288 × 96 | Rest, curious, tall from left to right |
| `all-characters.png` | 384 × 96 | Crow, rest, curious, tall from left to right |

All game sprites have binary transparency, 16 opaque colors per sprite, and feet ending on zero-based row 85. Their shared anchor is `(48, 86)`, immediately below the feet. Both night heron wings and feet retain their placement; rows 62–95 are exactly identical in all three exported heron frames. The shared heron palette prevents color shifts between poses.

`@8x` individual images and `@4x` contact sheets are nearest-neighbor enlargements for inspection. Use the 96 × 96 files or the 288 × 96 sheet in the game. Rendering should use `imageSmoothingEnabled = false` on Canvas 2D, or `image-rendering: pixelated` in CSS.

`manifest.json` supplies sheet positions and anchor data. `palettes.json` supplies the two 16-color palettes. `validation.json` records actual exported dimensions, color counts, transparency, bounds and shared-base checks.

## Source and production record

`source/` preserves the four original 1254 × 1254 generated PNGs and the revised tall-neck source `night-heron-tall-v2.png`. Full generation and edit prompts are in `generation-prompts.json`. The heron resting source was used as the visual reference for the curious pose, then the curious pose for the tall pose. The v2 edit thickens the tall pose's neck to approximately twice its original width, blending into the head and chest while retaining its height and foot position. The current tall sprite and pose sheets use v2; the original source remains available. No third-party character art, icons, photos or species recordings were used.

The final game export samples the generated artwork on a uniform grid with nearest-neighbor sampling, maps it to the documented species palette, applies binary alpha and a common foot baseline, and reuses the resting heron's lower pixel layer. This removes source antialiasing and tonal variation while preserving the generated designs.

The export can be reproduced with Node.js and `sharp` installed:

```powershell
node tools/export-birds.cjs
```

If `sharp` is bundled separately, set `BIRD_IMAGE_MODULES` to the directory containing its package before running the script.

These are static character poses. In-between animation frames and the desktop application described in the broader project brief are outside this character-art delivery.
