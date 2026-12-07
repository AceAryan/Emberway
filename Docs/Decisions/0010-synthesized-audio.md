# 0010 — Synthesized audio with hand-made 2D spatial mixing

**Status:** Accepted (Phase 5.5)

## Context
The game needed sound everywhere, including hunters you can hear *directionally* before you see them. Assets are produced by Claude, not bought or recorded.

## Decision
- Every sound is synthesized by Python scripts (`Tools/AudioGen`, numpy/scipy): subtractive and formant synthesis, convolution reverb, deterministic seeds. WAVs + stable `.meta` files are committed and loaded from `Resources` by id.
- One code-built `AudioManager` with a voice pool. Unity's 3D audio is **not** used: in a side-scroller the listener (camera) sits 10 units in front of the scene, so 3D attenuation and panning behave poorly. Instead, the pure `AudioSpatial` maps the 2D offset to gain, pan and a low-pass cutoff (distance muffling), re-applied every frame for moving sources.

## Alternatives considered
- **Sound libraries / recorded foley:** better realism, but outside the "Claude makes the assets" workflow and licensing to track.
- **Unity 3D audio (spatialBlend = 1):** pan/attenuation depend on the camera's depth; tuning per camera distance is fragile.
- **FMOD / Wwise:** powerful, but heavy for the project's size and a new toolchain to learn.

## Consequences
- Sounds are stylized rather than realistic; changing one is a code edit plus a rebuild.
- Spatial behaviour is unit-tested and identical on every platform.
- Sound ids are strings: a typo logs one warning instead of failing to compile.
