# Audio

All sound is **synthesized** in Python (`Tools/AudioGen`) and played by a code-built `AudioManager` with hand-made 2D spatial mixing. [ADR 0010](../Decisions/0010-synthesized-audio.md).

## Generating
```
python Tools/AudioGen/build.py            # everything (~80 clips, ~10 s)
python Tools/AudioGen/build.py hunter     # only ids containing "hunter"
```
- `dsp.py`: envelopes, oscillators, noise (white/pink), Butterworth and time-varying state-variable filters, formant resonators, convolution reverb (decaying filtered noise), saturation, seamless loops.
- `voice.py`: gibberish hunter speech (glottal buzz → vowel formants, consonant bursts, phrase pitch contour), shouts, grunts, whistles; hound bark / growl / snarl / whine / sniff; dragon chirps.
- `build.py`: one function per sound (`@sound(id, peak_db, variants)`), deterministic seeds (identical bytes every build), peak-normalised per sound so relative levels are designed in code. Writes `Assets/_Project/Resources/Audio/{Sfx,Ambience}/*.wav` with stable `.meta` files: **normalize off**, ambience streamed at 22 kHz.

Variants are files `id_1 … id_n`; `Sfx.Play("id")` picks one at random, never the same twice in a row.

## Runtime

| Type | Role |
|---|---|
| `AudioManager` | Self-creating (`RuntimeInitializeOnLoadMethod`), `DontDestroyOnLoad`. Loads `Resources/Audio/Sfx`, groups variants. Pool of 28 `AudioSource`s (2D, each with an `AudioLowPassFilter`), re-mixed every `LateUpdate`. Two ambience sources crossfaded on `RoomEnteredEvent` (`Room.Ambience` → `amb_<name>`) |
| `Sfx` | Static API: `Play(id, position)`, `Follow(id, transform)`, `UI(id)`; volume, pitch, pitch jitter |
| `SoundEmitter` | Looping positional sound on an object while enabled (hearth crackle) |
| `AudioSpatial` | Pure (tested in `AudioTests`): gain / pan / low-pass cutoff from the offset to the camera |

### Directional mixing (`AudioSpatial`)
Full volume within 9 units of the camera centre, smooth fade to silence at 28; pan from the horizontal offset (±0.8 max at 11 units); low-pass from 22 kHz down to 900 Hz with distance; vertical distance weighted ×1.4. Off-screen hunters are quieter and muffled but clearly on one side.

## Music (Phase 8)
`Tools/AudioGen/music.py` is a tiny sequencer (pads, plucks, bells, flute, brass, choir, drums) with seeded melodies over fixed chord loops; each loop's reverb tail is wrapped to its start so it loops seamlessly. Mono, 22 kHz, `Resources/Audio/Music`. `AudioManager.SetMusic(id)` crossfades (2 s); rooms set `mus_<biome>` (builder), `BossEngagedEvent` switches to `mus_boss`, `BossDefeatedEvent` fades to silence and resumes the region's theme after 5 s. Music sources ignore `AudioListener.pause`.

| Id | Key / tempo | Feel |
|---|---|---|
| `mus_title` | D major, 72 | music box, pad, flute |
| `mus_forest` | G major, 92 | plucked arpeggios, flute, shaker |
| `mus_gloom` | A minor, 62 | dark pads, sub drone, sparse bells |
| `mus_cinder` | D phrygian, 108 | brass ostinato, taiko |
| `mus_gateway` | F lydian, 70 | choir, high bells |
| `mus_boss` | C minor, 144 | drums, driving bass, brass stabs, lead |

## Sound map

| Source | Sounds |
|---|---|
| Mira | `step` (every 1.15 units on the ground), `jump`, `land` (scaled by fall speed), `dash`, `swing` (pitch rises along the combo), `hit` (on the target), `hurt`, `death`, `parry_perfect`, `parry_imperfect`, `thorns` |
| Enemy attacks | `windup_<attack>` at windup start, `glint_parry` / `glint_danger` with the glint (the timing cue), `atk_<attack>` on Active, `posture_break`, `poof` |
| Enemy voices | `Enemy.VoiceClip(VoiceLine)` per archetype (Alert, Idle, Hurt, Attack, Death), played with `Sfx.Follow` so they move with the enemy. Idle lines every `IdleVoiceInterval` while calm: hunters mutter / whistle / laugh (`HunterVoice`, trapper pitch 1.08, gunner 0.88), hounds sniff / growl |
| Projectiles | `reflect`, `net_snare` |
| Dragon | `dragon_chirp` (idle, 8–16 s), `dragon_cheer`, `dragon_cry` while netted (every 2.5–4.5 s, so it can be found by ear), `net_cut` + `freed` |
| World / UI | `door`, `hearth_ignite`, `hearth_loop` (emitter on lit hearths), `rest`, `notice`, `hint`, `story` |
| Ambience | `amb_forest` (wind, gusting leaves, birds across the stereo field), `amb_cave` (drone, drips) |

## Adding a sound
Add a `@sound("id")` function in `build.py`, run the build, call `Sfx.Play("id", position)`. Missing ids log one warning and are skipped.
