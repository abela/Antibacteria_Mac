# AntiBacteria 3D key art (Steam capsules)

The Steam store images in the 3D cartoon style. Every character is a real 3D model, rendered and lit by code, then composed into each Steam size.

## Files

| File | Steam asset |
|---|---|
| `main_capsule_1232x706.png` | Main capsule |
| `header_capsule_920x430.png` | Header capsule |
| `small_capsule_462x174.png` | Small capsule |
| `vertical_capsule_748x896.png` | Vertical capsule |
| `library_capsule_600x900.png` | Library capsule |
| `library_header_920x430.png` | Library header (same image as the header capsule) |
| `library_hero_3840x1240.png` | Library hero (no text, as Steam requires) |
| `library_logo_1280.png` | Library logo (transparent) |
| `page_background_1438x810.png` | Page background (optional) |

## How it is made (`tools/`)

1. `chars/*.glsl` are the 3D models: hero cell, BigRedNoise (boss), RedNoise, BlueCorosia, Loctopus, Sunux, ShootingCorosia, Tentacle, CaterPillar.
   `common.glsl` + `main.glsl` hold the shared shapes and the light rig (warm key from the left, blue lamp from behind, pink rim).
2. `sprites.py` renders each character to a PNG with alpha (headless Chrome, WebGL). Output: `out/sprites/`.
3. `logo.py` builds the gold 3D title from the game's own pixel blackletter (`Docs/ArtDirection/Redesign/tools/blk.py`).
4. `capsules.py` lays out each Steam size and `compose.py` adds depth: fog, focus blur, shadows, glow, bloom. Output: `out/final/`.

Run from `tools/`: `python3 sprites.py && python3 logo.py && python3 capsules.py`
(needs Python with numpy, scipy, opencv, Pillow, and Google Chrome). To move a character, edit its line in `capsules.py`:
`cx, cy` = centre (0 to 1), `hfrac` = height as a share of the image, `z` = depth (0 = hero, + = further back, - = closer).

`brief/` is the older artist brief package and is not used by this art.
