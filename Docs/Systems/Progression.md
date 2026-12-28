# Progression (Phase 6)

The dragon's growth is the progression system. Mira gains **abilities** from the dragon, spends **sparks** on **skills** at hearths, and finds **heart shards**.

| Piece | Where | Notes |
|---|---|---|
| Rules (pure, tested) | `Systems/Progression.cs` | `Ability`, `AbilityIds`, `SkillCatalog`, `SkillTree`, `PlayerStats` (`ProgressionTests`) |
| Save data | `Save/SaveData.cs` (v2) | `Sparks`, `DragonStage`, `Abilities`, `Skills`, `Collected` (pickups, burned brambles, heart shards `shard:<room>/<x>_<y>`) |
| Runtime glue | `World/Progress.cs` | The only code that changes progression; publishes `SparksChangedEvent`, `AbilityGrantedEvent`, `DragonEvolvedEvent`, `ProgressionChangedEvent`. Works without a `GameSession` (in-memory fallback) |
| Art | `Resources/ProgressionArt.asset` | Filled by **Emberway → Setup → Phase 6 Progression** (also run by *Rebuild Rooms*) |

## Abilities
| Ability | Id | Source | Effect | Gates |
|---|---|---|---|---|
| Fireball | `fireball` | Forest boss (dragon stage 2) | `F` / RT: costs 1 ember, 2 damage + 30 posture, lights its path | Bramble walls (`%`) |
| Candle Light | `light` | Ember shrine in Gloom Hollows (`$`, `shrine: light`) | Dragon's glow radius 2.6 → 7.5 in dark rooms | Doors with `gate X: light` (wall of darkness) |
| Ember Wings | `wings` | Gloom boss (dragon stage 3) | Second jump in the air | High ledges; `gate X: wings` |

Embers (the parry meter) now fill from perfect parries **and** every 3rd landed sword hit, so the fireball is usable without perfect play.

## Skills
Twelve skills in four branches; each tier needs the one above it. Fire skills need the Fireball (Updraft needs Ember Wings).

| Branch | Tier 1 | Tier 2 | Tier 3 |
|---|---|---|---|
| Blade | Keen Edge (30): posture damage ×1.3 | Heavy Finisher (60): combo finisher +1 | Riposte (90): perfect parries deal 1 damage |
| Guard | Steady Hand (40): perfect window +0.04 s | Thick Cloak (80): hits of 2+ deal 1 less | Second Wind (120): once per rest, survive a lethal hit |
| Ember | Kindling (40): +2 ember capacity | Ember Mend (60): `Q` / B spends 3 embers to heal 1 | Warm Heart (100): Mend costs 2 |
| Fire | Blaze (60): fireball +1 damage | Flame Burst (100): fireballs explode (radius 1.7) | Updraft (80): double jump refreshes the air dash |

`PlayerController.ApplyStats()` re-reads `PlayerStats` on `ProgressionChangedEvent` (max hearts, ember capacity, parry window); combat code reads `Stats` directly.

## Currency and pickups
- **Sparks** drop from enemies (hound 4, hunters 8; `Enemy.SparkValue`) as `SparkPickup` orbs that home in on Mira. Saved with the next save. Shown by `SparksHUD` (self-creating).
- **Heart shard** (`+`): 4 shards = +1 max heart (`PlayerStats.MaxHealth = 5 + shards / 4`).
- **Spark jar** (`o`): break with the sword or a fireball for 25 sparks, once.
- **Ember shrine** (`$`): teaches the room's `shrine:` ability when Mira arrives with the dragon.
- **Bramble gate** (`%`): connected cells form one solid gate; a fireball burns it permanently (`bramble:<room>/<x>_<y>`). Sword hits show a hint.

## Hearth menu
After resting, `HearthMenu` opens (game paused, `MenuInput` navigation): **Skills** (grid of branches, buy with confirm), **Travel** (Phase 8, via `HearthMenu.TravelHandler`), **Leave**.

## Dragon stages
`SaveData.DragonStage` (1 walk, 2 hop, 3 flutter). `DragonCompanion.SetStage` swaps the `SpriteAnimationSet` (`DragonHop`, `DragonFlutter`). Stage 2 climbs 1-tile steps and drops off ledges; stage 3 flies beside and above Mira (`Fly`), ignoring terrain. `Progress.Evolve(stage)` is called by bosses (Phase 7).

## Layout keys
```
dark: yes            # nearly black room (global light 0.07)
gate A: light        # door A needs an ability, or flag:<name>
shrine: light        # ability taught by '$'
```
Grid: `%` bramble, `+` heart shard, `$` ember shrine, `o` spark jar. See [World](World.md).
