# Camera

Package: `com.unity.cinemachine` 3.1.4 · Tool: `Assets/_Project/Editor/CameraSetupTool.cs`

## Setup
Run **Emberway → Setup → Player Camera (Cinemachine)** with a scene open, then save the scene. The tool is idempotent: it reuses an existing `CinemachineCamera`.

| Object | Component | Configuration |
|---|---|---|
| Main Camera | `CinemachineBrain` | Drives the real camera from the active virtual camera |
| CM Player Camera | `CinemachineCamera` | Follows the `Player`-tagged object. Orthographic size copied from Main Camera |
| | `CinemachinePositionComposer` | Camera distance 10, damping (0.3, 0.4), dead zone 0.1 × 0.15 (screen fraction), look-ahead 0.2 s / smoothing 8 |
| | `CinemachineConfiner2D` *(optional)* | Added when a `CameraBounds` object with a `PolygonCollider2D` exists |

## Notes
- Tuning is done on the `CM Player Camera` components in the Inspector. The tool only provides defaults.
- Room-based confiners and camera transitions are planned for Phase 5 (World).
- Pixel-perfect rendering (URP Pixel Perfect Camera + Cinemachine pixel-perfect extension) is deferred to Phase 8.
- The editor assembly `Emberway.Editor` (Editor-only) references `Emberway` and `Unity.Cinemachine`. Runtime code does not depend on Cinemachine.
