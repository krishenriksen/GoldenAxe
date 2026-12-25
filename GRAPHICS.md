# Browser graphics audit

The browser combines a cached background painting, the game’s lighting and terrain, and a display-resolution canvas for fighters, effects and the HUD. The simulation owns the camera, poses, combat, depth order, spell timing and tide. Changing the browser width changes the view without changing collision geometry.

## Coverage by stage

| Stage | What changed | What to check in motion |
| --- | --- | --- |
| 1 | Forest ledge, rock face, path and village approach | Jump onto the shelf from each approach. Watch the change from dirt to wet paving. |
| 2 | Moonlit forest camp | Check sleeping heroes, firelight, potion pickups and thief exits. |
| 3 | Turtle crossing, huts, waterfront and animated surf | Ride both dragons along the shore. Check that the waves stay below the HUD during camera shake. |
| 4 | Harbor camp | Check the rear walking lane against the dock edge. |
| 5 | Turtle head, pier, open sea, animated eye and castle approach | Jump the broken pier in each direction and check foreground occlusion. |
| 6 | Riverside camp | Check fire shadows and co-op spacing. |
| 7 | Eagle feathers, stepped paths, timber walkway and skeleton mounds | Check emerging skeletons on each elevation and the sky during flight. |
| 8 | High castle terrace camp | Check the back lane and the edges of ultrawide views. |
| 9 | Eagle head, eye, sea, bridge, ramparts, boss transformation and rescue | Check the chain positions and axe impact during the final sequence. |
| 10 | Glass Strand, lighthouse, crystal coast and shipwreck | Check glints along the tide line and the raiders’ forward lunges. |
| 11 | Thorn Vault, moonlit gate, waterfalls and drifting lights | Check the approach to the arch and the wraiths’ flank move. |
| 12 | Cinder Foundry, iron chains, ember drift and the forge | Check the slam warning against the grounded hit area and the boss meter in co-op. |
| 13 | Whalegrave Bay, wrecks and sea spray | Check the Mariners’ charge at the edge of the surf. |
| 14 | Wreck camp | Check the campfire and the thieves against the shoreline. |
| 15 | Amberwood, shrine and falling leaves | Inspect the foxes’ blades during jumps and recovery. |
| 16 | Woodland camp | Check firelight and the path in front of the waterfall. |
| 17 | Skychain Pass, bridge and lightning | Watch the warning circle stay in place when its target moves. |
| 18 | High camp | Check the three thieves and the back of the terrace. |
| 19 | Mirror Glacier, ice vaults and snow | Check the contrast of shadows on the ice. |
| 20 | Aurora camp | Check the centered camp on ultrawide displays. |
| 21 | Eclipse Keep, sun banners and embers | Dodge both marked lanes and check the health meter in co-op. |

## Story maps

The four story screens and the victory album share a new parchment painting. The browser draws each red route as a vector path and reveals it under the quill using the arcade ink tiles. The narration uses the original line breaks and reveal times. The desktop game and custom map recordings keep their original artwork.

To check the sequence, watch the turtle appear on the second map and the eagle on the fourth. Pause during the quill animation, then resume and skip. After the rescue, check that the photos land over the parchment and fade with it.

The island has its own illustrated map with three animated route segments and an epilogue. Its three panoramas share a texture, with each horizon aligned to the rear of the walkable lane. The three enemy designs use six painted poses apiece, with existing combat scripts for body bounds and recovery. Their special moves run on the simulation clock.

The Hollow Sun has a second chart with five route segments, five scrolling panoramas and four campsite paintings. Its four new enemies use six poses each. The simulation locks the spell target in world coordinates and projects the warning into each browser’s view. The warning grows over 48 ticks, followed by a single damage check and 24 ticks of recovery.

## Fighters and effects

The character and HUD canvas follows the display’s pixel density up to about 8.4 million pixels. The browser aligns painted poses to physical pixels and caches sharpened copies for enlarged poses. The cache holds up to four million pixels (16 MiB of RGBA data). Check the same walk cycle at fractional zoom and after moving between displays.

The new sheets map 518 distinct source frame IDs. They cover riders and mounts, later enemies and bosses, villagers, thieves, sleeping heroes, spell effects and the castle finale. The renderer projects each rider independently while preserving the combined footprint for victory photos. Fallen enemies keep their painted pose during the gradual stone tint.

The browser uses painted frames for fire walls, fireballs, eruptions of rock and smoke, flaming skulls and the full dragon summon. Other effects use the original palette data with cached shading, animated lightning branches, sparks and glow. The surf follows the original camera projection and fade. Smaller reflections move with the simulation clock.

## Remaining work

- **Animation consistency.** Check weapon lengths, fingers, saddle contact, outlines and body proportions frame by frame. The automated checks catch missing frames and empty cells. They cannot judge how well one painted pose flows into the next.
- **Scenery.** Some transitions blend between different perspectives. The paintings approximate the original terrain. Check jumps and narrow edges in a full playthrough. Most distant waves, clouds and waterfalls are painted into the background.
- **Effects.** Large mirrored eruption components, meteor rims and some short transition frames still use source pixels. The browser also retains the original renderer for unmapped frames. Detailed particles and color filters can be expensive on mobile browsers.
- **Other screens.** Pause text, dialogue boxes and the individual victory photos retain their arcade artwork. The desktop renderer retains its own drawing path.
- **Loading.** The browser decodes all sheets up front. Measure cold starts and memory on older phones before adding more. Stage-specific preloading could reduce the initial download.
