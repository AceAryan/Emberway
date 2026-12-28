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
**5.6: three skill trees** (inspired by Marvel's Spider-Man Remastered): Blade, Guard and Kindred, 22 skills. Each tree has 4 tiers, two roots and paths that cross. A skill needs **any one** of its parents (`SkillDef.Parents`). Gates:
- **Tier 3** needs the dragon at stage 2 (`StageGate`).
- **Capstones** need stage 3 and 4 skills already in that tree (`TreeGate`).
- Abilities still gate the fire skills.

**Respec is free at any hearth:** one tree or all of them go back into sparks (`SkillTree.Refund`, `Progress.RefundSkills`). Every Phase 6 skill id still exists, so old saves load.

| Tree | Tier 0 | Tier 1 | Tier 2 (dragon stage 2) | Capstone |
|---|---|---|---|---|
| Blade | Keen Edge 30 (posture ×1.3) · Quick Draw 30 (swing recovery ×0.8) | Heavy Finisher 60 (finisher +1) ← Keen · Ember Edge 60 (finisher gives 1 ember) ← Keen/Quick | Riposte 90 ← Heavy · Executioner 90 (finishing a broken foe heals 1) ← Heavy/Edge | Ember Blade 150: after a perfect parry the next hit +2 damage, ×2 posture |
| Guard | Steady Hand 40 (perfect +0.04 s) · Iron Stance 40 (guard fill ×0.7) | Thick Cloak 80 ← Steady/Iron · Light Feet 60 (dash cooldown ×0.7) ← Iron | Second Wind 120 ← Cloak · Counterweight 100 (perfect-parry posture ×1.5) ← Cloak/Feet | Sun Parry 150: perfect parries flare, staggering foes within 3.2 |
| Kindred | Kindling 40 (+2 embers) · Dragon's Gift 40 (sparks ×1.25) | Ember Mend 60 ← Kindling · Blaze 60 (Fireball) ← Kindling/Gift | Warm Heart 100 ← Mend · Flame Burst 100 ← Blaze · Updraft 80 (Ember Wings) ← Mend/Blaze | Ember Surge 150: full embers → sword hits +1 |

`PlayerController.ApplyStats()` re-reads `PlayerStats` on `ProgressionChangedEvent` (max hearts, ember capacity, parry window); combat code reads `Stats` directly.

## Currency and pickups
- **Sparks** drop from enemies (hound 4, hunters 8; `Enemy.SparkValue`) as `SparkPickup` orbs that home in on Mira. Saved with the next save. Shown by `SparksHUD` (self-creating).
- **Heart shard** (`+`): 4 shards = +1 max heart (`PlayerStats.MaxHealth = 5 + shards / 4`).
- **Spark jar** (`o`): break with the sword or a fireball for 25 sparks, once.
- **Ember shrine** (`$`): teaches the room's `shrine:` ability when Mira arrives with the dragon.
- **Bramble gate** (`%`): connected cells form one solid gate; a fireball burns it permanently (`bramble:<room>/<x>_<y>`). Sword hits show a hint.

## Hearth menu
After resting, `HearthMenu` opens (game paused, `MenuInput` navigation): **Skills** (`UI/SkillTreeView`: one tree at a time with tabs; Tab / LB / RB or walking off the edge switches tree; R / Y resets the tree, T / X resets everything, each confirmed by pressing again; learned links glow gold and new skills punch out), **Travel** (Phase 8, via `HearthMenu.TravelHandler`), **Leave**.

## Dragon stages
`SaveData.DragonStage` (1 walk, 2 hop, 3 flutter). `DragonCompanion.SetStage` swaps the `SpriteAnimationSet` (`DragonHop`, `DragonFlutter`). Stage 2 climbs 1-tile steps and drops off ledges; stage 3 flies beside and above Mira (`Fly`), ignoring terrain. `Progress.Evolve(stage)` is called by bosses (Phase 7).

## Layout keys
```
dark: yes            # nearly black room (global light 0.07)
gate A: light        # door A needs an ability, or flag:<name>
shrine: light        # ability taught by '$'
```
Grid: `%` bramble, `+` heart shard, `$` ember shrine, `o` spark jar. See [World](World.md).
