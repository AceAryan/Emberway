# Combat

`Scripts/Components/DamageInfo.cs`, `Scripts/Systems/AttackStep.cs`, `Scripts/Systems/AttackHitbox.cs`, `Scripts/Entities/Player/PlayerController.cs`, `Scripts/Entities/Enemies/Enemy.cs`, `Scripts/UI/HealthHUD.cs`

## Damage model

```mermaid
flowchart LR
    AH[AttackHitbox<br/>player combo] -->|DamageInfo| E[Enemy.TakeDamage]
    EN[Enemy contact<br/>overlap check] -->|DamageInfo| P[PlayerController.TakeDamage]
    E --> HC1[HealthComponent]
    P -->|unless invulnerable| HC2[HealthComponent]
    HC2 -->|HealthChanged| P -->|PlayerHealthChangedEvent| HUD[HealthHUD]
```

`DamageInfo { Amount, SourcePosition, Knockback, Source, PostureDamage, Parryable }`. Knockback pushes the target away from `SourcePosition` horizontally. `Entity.TakeDamage(DamageInfo)` returns whether damage was applied; `TakeDamage(int)` is a convenience overload.

## Player combo

| Hit | Trigger | Damage | Startup | Active | Recovery | Knockback |
|---|---|---|---|---|---|---|
| 1 palm | `Attack` | 1 | 0.0625 | 0.125 | 0.0625 | 2 |
| 2 rising palm | `Attack2` | 1 | 0.0625 | 0.125 | 0.0625 | 2 |
| 3 spinning kick | `Attack3` | 2 | 0.125 | 0.125 | 0.125 | 9 |

- Values are `AttackStep` entries in `PlayerController._combo` (Inspector-editable). Each clip lasts startup + active + recovery.
- **Input buffer:** a press during a hit queues the next hit, which starts when the current one ends. Hits never overlap.
- **Grace window:** a press within `_comboGraceTime` (0.25 s) after a hit ends continues the combo. Otherwise the combo restarts at hit 1.
- **Finisher cooldown:** `_finisherCooldown` (0.35 s) after hit 3.
- The hitbox is enabled only during *Active*, configured per step (`AttackHitbox.Configure`). Each activation hits each enemy once.
- Getting hurt cancels the combo.

## Player hurt

| Parameter | Default | Behaviour |
|---|---|---|
| `_hurtStunTime` | 0.25 s | No control. Knockback plays out under gravity |
| `_invulnerabilityTime` | 1 s | Damage ignored, sprite blinks every `_blinkInterval` (0.08 s) |
| `_hurtLift` | 5 | Upward knockback speed |

`IsInvulnerable` = post-hit invulnerability **or dashing** (dash = dodge) **or respawning**. The player faces the attacker when hit.

## Death and respawn (interim)
`Die()` publishes `PlayerDiedEvent` and starts `RespawnRoutine`: freeze (Rigidbody not simulated), hide after 0.4 s, wait `_respawnDelay` (1.2 s), move to the spawn point (the position at `Awake`), restore full health, 1.5 s invulnerability, publish `PlayerRespawnedEvent`. `GameManager`: `PlayerDiedEvent` → GameOver, `PlayerRespawnedEvent` → Playing. Phase 5 replaces the spawn point with checkpoints.

## Enemies
- **Pass-through:** each enemy calls `Physics2D.IgnoreCollision` between its body collider and the player's body collider ([ADR 0004](../Decisions/0004-contact-damage.md)).
- **Contact damage:** every physics step, `Collider2D.Distance(...).isOverlapped` against the player deals `_damage` with `_contactKnockback` (7). The player's invulnerability prevents repeated hits. **5.6:** only while a Body attack is Active (lunge, ram, dive, charge, swoop). Passive touch damage is off by default (`_passiveContactDamage`, or override `PassiveContactDamage`), Nine Sols-style, so standing close to fight is safe; enemies' attacks are what hurt.
- **Sword reach (5.6):** each swing sizes the hitbox to its visible slash arc (`PlayerController.SwingShape`; `PlayerFx.Slash` plays `Resources/Fx/slash_1|2|3` from `Tools/ArtGen/slash_art.py`). Swings 1–2 reach about 1.5 units (box 1.35×1.15); the finisher reaches about 2 (1.8×1.4).
- **Hit reaction:** white flash (`_hitFlashTime` 0.08 s). Knockback hits also stun the enemy (`_hurtStunTime` 0.25 s), which suspends `FixedUpdateBehavior` so the knockback velocity plays out.

## Health HUD
`HUD` canvas (Screen Space Overlay, Scale With Screen Size, reference 640×360) → `Hearts` (`HealthHUD`). One heart per max HP (player max = 5), full/empty sprites from `ui_hearts.png`, lost hearts pop to 1.5× for 0.2 s. Driven solely by `PlayerHealthChangedEvent`; the player publishes its initial health in `Start`.

## Parry (Phase 3)

Timing rules live in the pure `ParryTimer` (`Systems/ParryTimer.cs`, `ParryTimerTests`), serialized on the player as `_parry` (Phase 5.5 rework, [ADR 0011](../Decisions/0011-parry-timing.md)):

| Parameter | Default | Behaviour |
|---|---|---|
| `Window` | 0.4 s | Window opened by `OnParry` (Right mouse / gamepad left shoulder). The player is planted on the ground |
| `PerfectWindow` | 0.2 s | Parryable hits within this time of the press are **perfect** (5.6: was 0.16; Sekiro ≈ 0.2, Nine Sols ≈ 0.13 + a 0.5 s imprecise window) |
| `LateGrace` | 0.08 s | 5.6: a parryable hit with no window open is **held** this long; a press in that time is still **perfect** ([ADR 0016](../Decisions/0016-parry-late-grace.md)) |
| `Rearm` | 0.15 s | A new press is allowed this soon after the last one (an early press doesn't lock you out). Re-pressing during an open window counts the old one as a whiff |
| `SpamPenalty` / `MinPerfectWindow` / `SpamMemory` | 0.04 / 0.06 / 0.8 s | Each whiff in the last 0.8 s shrinks the perfect window by 0.04 s (floor 0.06). A successful parry clears it |
| `SuccessRearm` | 0.05 s | After a successful parry, ready again almost at once (combos) |
| `_parryBuffer` | 0.1 s | A press during a dash / hurt fires as soon as parrying becomes possible |
| `_perfectParryPosture` / `_imperfectParryPosture` | 40 / 10 | Posture dealt to the attacker (`Enemy.OnParried`) |
| `_perfectParryFreeze` / `_imperfectParryFreeze` | 0.16 / 0.05 s | Hit-stop on parries (5.6; `_parryHitStop` 0.1 s remains for guard breaks) |
| `_hitsToRecoverHeart` | 2 | Landed hits per recoverable heart |
| `_maxEmber` | 5 | Ember pips |

Only hits with `Parryable = true` can be deflected (enemy attacks; body contact is never parryable).
- **Perfect:** no damage, attacker stunned 0.5 s and pushed back, +1 ember (`EmberChangedEvent`), hit-stop, `fx_parry_perfect`.
- **Imperfect:** `min(damage, HP − 1)` hearts become *recoverable* (never lethal), attacker stunned 0.2 s, player pushed back, 0.2 s invulnerability, `fx_parry_imperfect`.
- **Recoverable hearts** (`RecoverableHealth`): each `AttackHitbox.Hit` advances recovery, and every 2 hits heals one heart. Any unblocked hit, or a respawn, clears them.
- `ParryEvent { Perfect, Position }` is published for audio and VFX listeners.

**Parry feedback (5.6, `Visuals/ParryFeedback.cs`).** Press: `parry_ready` swish. Perfect: 0.16 s freeze, gold screen flash, two shockwave rings, radial speed-line sparks, a gold flash on Mira, chromatic pulse (`RoomLighting.Pulse`), heavier `parry_perfect`, gamepad rumble. Imperfect: 0.05 s freeze, grey ring, short rumble. With **Settings → Parry guide** (default on): a **timing ring** shrinks onto the attacker and closes exactly when the hit lands, and `EARLY` (imperfect) / `LATE` (pressed within 0.35 s after being hit) labels appear above Mira.

**Directional parry and difficulty (5.6).** Mira deflects only hits from the side she faces; hits from straight above (|dx| < 0.35) count as front. Holding a direction while pressing parry turns her first. A parryable hit from behind lands, with a `BEHIND!` label. **Settings → Parry timing** (`ParryDifficulty`, pure, tested) retunes the timer:

| Preset | Perfect | Window | Late grace | Directional |
|---|---|---|---|---|
| Story | 0.30 s | 0.55 s | 0.14 s | no |
| Normal | 0.20 | 0.40 | 0.08 | yes |
| Hard | 0.15 | 0.35 | 0.05 | yes |
| Extreme | 0.10 | 0.30 | none | yes |

Skill bonuses add on top. The level is re-read whenever it changes.

**Every landed sword hit (5.6):** 0.045 s hit-stop (0.09 s on a kill), sparks and a small impact ring.

**Telegraph timing (Phase 5.5).** An attack's windup is shown in two beats: the tint builds slowly from the start of the windup, then the **glint** (sprite + `glint_parry` / `glint_danger` sound) fires a *fixed* time before the Active phase: `EnemyAttack.GlintLead` (default melee 0.3 s, body 0.22 s, projectile 0.15 s). With ~0.2 s human reaction time, pressing on the glint lands inside the perfect window regardless of how long the windup is. **5.6:** projectile attacks only glint quietly at the shooter; the shot itself glints (sound + ring) when it is `Projectile.GlintLead` (0.32 s) from reaching Mira, so the cue matches the moment of impact at any distance.

## Posture (Phase 3)
`PostureComponent` (added to every enemy, at runtime if missing) wraps `PostureMeter`:

| Parameter | Default |
|---|---|
| Max posture | 100 |
| Decay delay / rate | 1.5 s / 25 per second |
| Break duration | 2 s |

Sources: combo hits (`AttackStep.PostureDamage` 10 / 10 / 25) and parries (40 / 10). At max: **posture break**. The enemy is staggered for the break duration, tinted, harmless (no contact damage), with a hit-stop (0.15 s) and `fx_posture_break`. The player's next hit is a **finisher**: damage is raised to the enemy's remaining health (lethal for normal enemies), with a hit-stop (0.12 s); a surviving enemy recovers immediately. A world-space `PostureBar` above the enemy shows posture (hidden at 0, orange → red, flashing while broken).

## Hit-stop and effects
- `HitStop.Freeze(duration, scale = 0)` sets `Time.timeScale` and restores it after `duration` real seconds. Overlapping calls extend the freeze. It doesn't restore if something else changed the time scale meanwhile.
- `OneShotEffect.Spawn(frames, position, fps)` plays a sprite sequence in unscaled time and destroys itself.
- `CombatFx` (ScriptableObject at `Resources/CombatFx.asset`) holds the effect sprite arrays; `CombatFx.Play(frames, position)`.

## HUD
Hearts: full / recoverable (ember outline) / empty, popping on loss and regain. Ember pips (`EmberHUD`) sit below the hearts. Both use the `IconRow` helper.

## Setup
Run **Emberway → Setup → Phase 2 Combat (Animations + HUD)**, then **Emberway → Setup → Phase 3 Parry & Posture**, then **Emberway → Setup → Phase 4 Enemies & Dragon**, once per project/scene. Phase 2 creates the `Attack2`, `Attack3` and `Hurt` clips and Animator states/triggers, sets the player's max health and builds the heart HUD. Phase 3 adds the `Parry` clip/trigger, `Resources/CombatFx.asset`, recoverable hearts, the ember row, combo posture values and enemy `PostureComponent`s.

## Enemy attacks and projectiles (Phase 4)
- Enemy attacks are `EnemyAttack` data run by the shared Attack state ([Enemies](Enemies.md)). **Gold** glint/pulse: parryable. **Red**: `Unblockable` (`Parryable = false`); parrying doesn't help, dash i-frames or distance do.
- A parried hit notifies `DamageInfo.Receiver`: `ParryReceiver` if set, else the `Source` if it implements `IParryReceiver`. Enemies take posture and stun; projectiles react themselves.
- `Projectile` (code-spawned, overlap-checked each physics step against all colliders incl. triggers):

| Outcome | Result |
|---|---|
| Lands on Mira | Damage (+ net root for `NetProjectile`) |
| Mira dashing / invulnerable | Keeps flying |
| Perfect parry | **Reflected** at the shooter (×1.4 speed, gold tint); hits enemies for its damage + reflect posture (pellet 35, net 30 + 1.5 s entangle) |
| Imperfect parry | Breaks (poof); normal imperfect-parry cost |
| Ground | Breaks (poof) |

- **Net root:** `PlayerController.TryNet(duration)` after the net's damage lands. 1.2 s; every action press or stick direction change cuts 0.12 s (`RootStatus`). No moving, jumping, dashing, attacking or parrying while rooted. Cleared on respawn.

## Player guard (Phase 7)
Imperfect parries fill a guard meter (+34 of 100), perfect parries relieve it (−20), and it decays (35/s) after 1.2 s without blocking. When it fills, the hit that filled it lands (as unblockable damage) and parrying is disabled for 1.1 s. Tunables under *Guard (Phase 7)* on `PlayerController`; UI `GuardHUD`. See [Bosses](Bosses.md).
