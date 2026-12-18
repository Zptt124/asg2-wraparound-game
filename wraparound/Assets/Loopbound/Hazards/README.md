# LOOPBOUND | Shared hazard prefabs

For Unity 2022.3.62f1. Open the **wraparound** project after pulling the full branch.
Drag the prefabs from **Assets/Loopbound/Hazards** into a level. No scene references,
tags or Inspector wiring are required in Level01, Level02 or Level03.
The existing layouts have not been changed.

| Prefab | Place the root at | Default active trigger (world units at scale 1) |
| --- | --- | --- |
| ElectrifiedFloor | Top centre of a solid platform, over the walkable surface | 1.32 wide, from 0 to 0.20 above the surface |
| ElectricArc | Surface midway between the two terminals | 1.55 wide, from 0.18 to 0.46 above the surface |
| SecurityScanner | Base of the vertical beam on a safe waiting platform | 0.22 wide, from 0 to 2.76 above the surface |

**Keep the solid deck under the hazard.** These prefabs are triggers. They do not support Pip.
Enable Gizmos and select the root to inspect the green Box Collider 2D bounds.
The glow and stray sparks are decorative. Scale the root along X for a wider floor or arc.
Scale the scanner along Y to fit an opening. Keep a safe landing and waiting space on both sides.
Do not place triggers over a spawn, checkpoint or forced wrap arrival.

### Inspector

- **Always** starts on scene entry. **After Key** waits for the key (Core B in Level03).
  **After Core A** requires the Sync Hub power lift. Unpowered devices are hidden.
- **Frames Per Second** controls the floor and arc animation, not damage.
- Scanner timing is in seconds. Teal is safe, amber is a warning and solid red triggers a hit.
  Phase Offset advances the cycle on activation. A device may start live if its offset falls in the red phase.
  All time pauses with the game. Changing one instance does not affect the other gates.
- Hits restart Level01/02. In Level03 they restart the level before Core A and use the existing
  recovery system after Core A. R still resets the whole stage.
- Keep this component and renderer on the prefab root. Do not add the legacy Laser script.
  The new scanners show their state locally. The existing exit HUD still follows the original exit scanner.

### Suggested placements from the V2 sketch (not installed)

| Level | Floor | Arc | Scanner | Safe / warning / danger | Second gate offset |
| --- | --- | --- | --- | --- | --- |
| 01 | H1 | - | H2 after key | 3 / 1 / 1.2 | 0 |
| 02 | H1 | H3 | H2 always, H5 after key | 2.5 / 0.8 / 1.5 | 2.4 from H4 |
| 03 | H1 | H7 | H2 + H3 always, H5 + H6 after key | 2 / 0.75 / 1.6 | 2.175 |

Keep Level02 H4 and Level03 H4/H8 as the existing specialised lasers.
Test each new placement with the actual player and update Watch Demo routes after layout changes.

### Artwork and attribution

- [Metal grate texture](https://opengameart.org/content/metal-grate-texture) by Luke.RUSTLTD,
  [CC0](https://creativecommons.org/publicdomain/zero/1.0/). Cropped and layered as the A-grade grate insert.
- [lightning](https://opengameart.org/content/lightning) by wreaderror, CC0.
  Luminance masked, tinted orange and layered with sparks in twelve-frame sequences.
- [Lasers and beams](https://opengameart.org/content/lasers-and-beams) by Rawdanitsu, CC0.
  The scanner uses the existing LOOPBOUND Ray0 artwork, re-exported for SpriteRenderer.
- [Hand-painted textures](https://opengameart.org/content/big-pack-of-hand-painted-tiling-textures) by Drummyfish, CC0.
- [Rusted Metallic Plate Texture](https://opengameart.org/content/rusted-metallic-plate-texture)
  by Philman401 (2010), [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/).
  Cropped, tinted, scaled and layered on scanner housings. Retain these credits when sharing.

The animated composites were assembled with AI-assisted code from the project preview and the sources above.
