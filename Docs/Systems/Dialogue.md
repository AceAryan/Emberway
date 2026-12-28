# Dialogue and the ending (Phase 9)

## Dialogue
Conversations are text files in `Resources/Dialogue/<id>.txt`, one page per line:
```
# comment
trapper: There she is!
mira: Let it go. It's only a baby.
dragon: *chirp!* (It hides behind your boots.)
```
| Piece | Where | Notes |
|---|---|---|
| Parser (pure, tested) | `Story/DialogueScript.cs` | `speaker: text`; `\n` = line break; unknown speakers are errors (`DialogueTests`) |
| Speakers | `Speakers` (same file) | id → name, portrait (`Resources/Portraits/portrait_<id>`), side, voice blip (`talk_*`), pitch, name colour |
| Box | `UI/DialogueBox.cs` | `DialogueBox.Play(id, onDone)` / `PlayAndWait(id)`. Bottom panel, 256 px portrait (right-side speakers mirrored), typed text at 46 chars/s with voice blips every 3rd letter; Confirm completes the line, then advances. Pauses the game; Mira can't act; the pause menu stays closed |
| Room trigger | `World/DialogueZone.cs` | Layout `talk N: <id>` → 3×6 trigger, plays once per save (flag `talk_<id>`) |

Speakers: `mira`, `dragon`, `trapper`, `gunner`, `mother`, `father`, `warden`, `narrator` (no portrait, italic).

| Dialogue | Where |
|---|---|
| `clearing_hunters` | Clearing, first walk in |
| `boss_hunters`, `boss_cinder` | `BossArena` on engage, before the title card (once per save) |
| `won_hunters`, `won_cinder` | `BossArena` victory, before the rewards |
| `gloom_enter`, `cinder_enter`, `gateway_arrive` | first rooms of each region |
| `finale_gate` | at the realm gate |

## Cutscenes added
| Id | When (`CutsceneDirector`, once per save) |
|---|---|
| `evolve2` / `evolve3` | `DragonEvolvedEvent` stage 2 / 3, 5 s later and after any dialogue or menu |
| `peak` | `BossDefeatedEvent` for the Ashen Warden |
| `finale` / `finale_ng` | played by `Finale` (`finale_ng` in New Game+) |

## The ending
The layout tile `=` builds the `RealmGate` (animated `gate_realm` sprite, trigger, light) in `Gateway_02`. Walking up to it runs `Story/Finale.cs`:

```mermaid
sequenceDiagram
    participant G as RealmGate
    participant F as Finale
    G->>F: Begin
    F->>F: lock Mira, gate flares (gate_open), music mus_gateway
    F->>F: DialogueBox finale_gate
    F->>F: CutscenePlayer finale / finale_ng
    F->>F: flags game_complete, dragon_home, memento; respawn = Hut; save
    F->>F: GameCompletedEvent, GameState.GameCompleted
    F->>F: Credits (scroll, run stats)
    F->>F: back to the title
```
After the ending the dragon stays hidden (`CompanionDirector`, flag `dragon_home`) and the gate only shows a notice. The memento waits in the Hut for New Game+ (Phase 10).
