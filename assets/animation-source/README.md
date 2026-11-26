# Editable pixel animation sources

wing-poses.json defines a rounded stepped feather fan, shoulder pivot, per-species sampling regions and a continuous 12-pose angular cycle. build-game-assets.cjs textures the fan with the original folded-wing pixel palette, adds overlapping covert clusters, and rotates it with nearest-neighbor raster sampling. The far wing is smaller and sits behind the body. No flat triangular spikes, mirrored horns or standing-pose interruptions are used in the flight cycle. Dragged birds retain their feet; flight birds tuck them.

The JSON and exporter are editable source; generated motion contact sheets provide review. Character originals and the approved thick-neck heron remain unchanged.

0.4.0 keeps the complete lower abdomen and tail in flight. The exporter draws tucked feet separately instead of cropping every species at row 79; the heron's belly reaches row 83. Hop sheets contain anticipation, tucked feet and landing poses; world height and displacement come from the engine, so they are not doubled by shifting the raster. Motion contact sheets use a four-column grid at integer 2× scale for review.
