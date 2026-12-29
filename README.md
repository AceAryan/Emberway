<div align="center">

<a href="https://github.com/AceAryan/Emberway/releases/latest"><img src="Docs/Media/banner.png" alt="Emberway" width="100%"></a>

### A hand-made 2D action-metroidvania about a girl, a baby dragon, and the long way home.

[![Download](https://img.shields.io/github/v/release/AceAryan/Emberway?label=download&color=f08a3a&style=for-the-badge)](https://github.com/AceAryan/Emberway/releases/latest)
[![Trailer](https://img.shields.io/badge/watch-trailer-f7c454?style=for-the-badge)](https://acearyan.github.io/Emberway/#trailer)
[![Website](https://img.shields.io/badge/website-emberway-5fd3b0?style=for-the-badge)](https://acearyan.github.io/Emberway/)
![Platform](https://img.shields.io/badge/platform-Windows-4e7a4a?style=for-the-badge)
![Unity](https://img.shields.io/badge/Unity-6.3%20LTS-1b2b28?style=for-the-badge&logo=unity)

https://github.com/user-attachments/assets/887fa185-5c68-4b5c-8439-9c74f46e2741

</div>

---

<img align="right" src="Docs/Media/combat.gif" width="36%" alt="Parry and combo combat">

**The dragons left the world long ago. One was left behind.**

Mira lives alone in a hut at the edge of the forest. One night she finds two hunters with a red baby dragon tangled in their net. She cuts it free, and makes it a promise: she'll take it home, across the forest, through the glowing caves and over the burning heights, to the gate where its parents are waiting.

Emberway is a **parry-first action-metroidvania**. Read the glint, deflect the blow, break their guard, and finish them. The little dragon grows as you travel together and lends you its fire.

<br clear="right">

## Features

<table>
<tr>
<td width="50%"><img src="Docs/Media/shot_parry.jpg" alt="A perfect parry against the Ashen Warden"></td>
<td width="50%"><img src="Docs/Media/shot_forest.jpg" alt="Mira and the dragon fighting a hound in the forest"></td>
</tr>
<tr>
<td><b>Deflect, don't just dodge.</b> A gold glint means parry, a red glint means get out of the way. Perfect parries crack the enemy's posture; break it and your next strike is a finisher. Four timing presets, from <i>Story</i> to <i>Extreme</i>.</td>
<td><b>A companion that grows up.</b> The dragon follows, cheers, gets netted by hunters and needs saving, and evolves twice: it learns to breathe fire, then opens its wings.</td>
</tr>
<tr>
<td width="50%"><img src="Docs/Media/shot_gloom.jpg" alt="The Gloom caves"></td>
<td width="50%"><img src="Docs/Media/shot_gate.jpg" alt="The realm gate"></td>
</tr>
<tr>
<td><b>A connected world.</b> 30 rooms across four regions (Ember Forest, the Gloom, Cinder Heights, the Gateway), with hearths to rest at, fast travel, a world map, shortcuts and secrets.</td>
<td><b>Three bosses, one ending, then New Game+.</b> The Hunters, Gloomwing and the Ashen Warden. Break the memento in the hut afterwards to start again harder, keeping your skills.</td>
</tr>
</table>

- **Three skill trees** (Blade, Guard, Kindred) with branching paths and free respecs at any hearth
- **Smart enemies** that space themselves, feint, dodge your swings and counter-attack when you spam
- **Storybook cutscenes**, dialogue with character portraits, and an original synthesized soundtrack
- **Full controller support**, key rebinding, and accessibility options for parry timing and screen shake

## Play

1. Download **`Emberway-1.0.0-windows.zip`** from the [latest release](https://github.com/AceAryan/Emberway/releases/latest).
2. Unzip anywhere and run `Emberway.exe`. No installer.

| Action | Keyboard / mouse | Controller |
|---|---|---|
| Move | A / D or arrows | Left stick |
| Jump (hold for higher) | Space | A |
| Attack | Left click | X |
| Parry | Right click | LB |
| Dash | Left Shift | RB |
| Fireball (later) | F | RT |
| Mend (later) | Q | B |
| Interact / rest at a hearth | E or W | Y or Up |
| Map | Tab / M | View |
| Pause | Esc | Menu |

Every binding can be changed in **Settings**.

Testers can grab the **dev** zip instead: it adds a dev menu (replay any cutscene, teleport anywhere).

## How it's made

Everything in Emberway is made in this repository by one developer working with Claude: the code, the pixel art, the music and the sound.

- **Art is code.** Every sprite, tile, cutscene still and UI frame is drawn by Python generators in [`Tools/ArtGen`](Tools/ArtGen) from a fixed palette, so the whole look can be re-rendered or restyled in seconds.
- **Audio is code.** Sound effects, ambience and the music are synthesized with numpy/scipy in [`Tools/AudioGen`](Tools/AudioGen).
- **Rooms are text.** Each room is an ASCII layout ([`World/Rooms`](Assets/_Project/World/Rooms)) that an editor tool turns into a Unity scene, validated by tests.
- **The trailer is shot in-engine.** A showcase mode plays scripted shots with a parry assist and writes frames at a locked 30 fps; [`Tools/Trailer`](Tools/Trailer) cuts them to a generated score with the game's own sound effects.
- **Releases are one command** or one button: GitHub Actions builds both Windows builds with GameCI ([`Docs/Release.md`](Docs/Release.md)).

<details>
<summary><b>Architecture at a glance</b></summary>

- Unity 6.3 LTS, 2D URP, new Input System, Cinemachine 3
- Typed `EventBus<T>` between systems; game state machine; additive room scenes around a persistent core
- Pure C# rule classes (parry timing, posture, skill trees, save rules, room layouts) covered by EditMode tests
- Enemy AI on a small state-machine framework with Hollow Knight-style awareness and territory
- Code-built UI on a tiny pixel UI kit; JSON saves with atomic writes and three slots

Full technical docs: [`Docs/`](Docs/README.md) · Design decisions: [`Docs/Decisions`](Docs/Decisions) · Changelog: [`Docs/Changelog.md`](Docs/Changelog.md)
</details>

## Build from source

Open the project in **Unity 6000.3.15f1**, then **Emberway → Build Release (Windows)**. Or, with the Editor closed:

```powershell
./Tools/Release/release.ps1 -Version 1.0.1          # release + dev builds, zipped into Builds/
```

## Credits

Design, code, art and audio: **AceAryan**, with Claude (Anthropic).<br>
Font: [Pixelify Sans](https://fonts.google.com/specimen/Pixelify+Sans) by Stefie Justprince, SIL Open Font License.
