# Enemies

`Scripts/Entities/Enemies/Enemy.cs`, `PatrolEnemy.cs`

## Enemy (abstract)

| Field | Default | Purpose |
|---|---|---|
| `_moveSpeed` | 3 | Movement speed |
| `_damage` | 1 | Contact damage to the player |
| `_detectionRange` | 5 | Player detection radius (gizmo shown when selected) |
| `_contactKnockback` | 7 | Knockback applied to the player on contact |
| `_hurtStunTime` | 0.25 | Movement suspended after a knockback hit |
| `_hitFlashTime` | 0.08 | White flash duration when hit |

- Finds the `Player`-tagged object in `Awake` and ignores physics collisions with its body collider (pass-through; [ADR 0004](../Decisions/0004-contact-damage.md)). Contact is checked by overlap each physics step and deals damage.
- `TakeDamage` adds a hit flash and, for knockback hits, a short stun during which `FixedUpdateBehavior` is not called.
- `_rb` (Rigidbody2D) and `_posture` (PostureComponent, added at runtime if missing) are provided to subclasses.
- **Posture:** hits add `DamageInfo.PostureDamage`. A break staggers the enemy and disables contact damage, and the player's next hit is lethal (see [Combat](Combat.md)).
- `OnParried(perfect, postureDamage, parrierPosition)`: adds posture and stuns (0.5 s perfect / 0.2 s imperfect) with pushback.
- `Stun(duration, velocity)` + `OnStunned()` hook: decisions (`UpdateBehavior`) pause while stunned, and subclasses cancel attacks in `OnStunned`.
- `BuildContactDamage()` (virtual) defines what touching the enemy does. The default is unparryable body contact.
- Sprite tint priority: hit flash > broken > `TelegraphTint` (set by subclasses during wind-ups).
- While alive, `Update` calls the abstract `UpdateBehavior()` (decisions) and `FixedUpdate` calls the virtual `FixedUpdateBehavior()` (physics: velocity and forces only here).
- `Die()` destroys the GameObject (death VFX planned).
- `OnDrawGizmosSelected` is virtual: it draws the detection range. Overrides call `base`.

## PatrolEnemy

| Field | Default | Purpose |
|---|---|---|
| `_patrolDistance` | 4 | Half-width of the patrol range around the spawn X |
| `_chaseStopDistance` | 0.1 | Horizontal dead zone when chasing (no jitter under the player) |

- **Patrol:** direction is derived from position. Past `+_patrolDistance` it goes left, past `−_patrolDistance` it goes right, otherwise it keeps its direction. This makes it recover from any position (e.g. after a chase).
- **Chase:** moves toward the player's X while the player is within detection range.
- Direction is decided in `UpdateBehavior` and applied as velocity in `FixedUpdateBehavior`. The enemy faces its movement direction via `localScale.x`.
- Gizmos: detection range (red circle), patrol range (yellow line), attack range (orange box).
- **Lunge attack (Phase 3 parry target):** if the player is within `_attackRange` (2.2) and `_attackHeightTolerance` (1): wind-up 0.55 s (stands still, pulses the telegraph colour) → lunge 0.22 s at speed 10 (contact during the lunge is a **parryable** 1-damage, 9-knockback hit) → recovery 0.6 s (stands still) → cooldown 1.2 s. A stun cancels the attack. Phase 4 replaces this with the enemy AI framework.

## Adding an archetype
Derive from `Enemy`, implement `UpdateBehavior()` (and `FixedUpdateBehavior()` for movement), and add `Rigidbody2D`, `Collider2D` and `HealthComponent`. Tag it `Enemy`. A state-machine-based enemy framework replaces this pattern in Phase 4.
