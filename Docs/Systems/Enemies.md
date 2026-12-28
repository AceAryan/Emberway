# Enemies

`Scripts/Entities/Enemies/` (`Enemy.cs`, `EnemyAttack.cs`, `HoundEnemy.cs`, `TrapperEnemy.cs`, `GunnerEnemy.cs`) and `Scripts/AI/`.

## AI framework (Phase 4)

Every enemy owns a `StateMachine` (`Brain`): one current `IState` with `Enter` / `Tick` (Update, decisions) / `FixedTick` (FixedUpdate, movement) / `Exit`. States are small classes nested in their enemy (`State<TOwner>`), so they can read the enemy's private tuning fields. See [ADR 0007](../Decisions/0007-enemy-state-machine.md).

```mermaid
stateDiagram-v2
    [*] --> Patrol
    Patrol --> Alert: sees player
    Alert --> DecideState: after _alertTime
    DecideState --> Engage: player detected (subclass state)
    Engage --> Attack: StartAttack(attack)
    Attack --> DecideState: finished
    Engage --> ReturnHome: player lost (Patrol property)
    ReturnHome --> DecideState: sees player again
    ReturnHome --> Patrol: home (reset health/posture)
    Patrol --> Stunned: hit / parried / broken
    Engage --> Stunned
    Attack --> Stunned: (attack cancelled)
    Stunned --> DecideState: timer over and not broken
```

| Shared state (in `Enemy`) | Behaviour |
|---|---|
| **Patrol** | Walks ±`_patrolDistance` around the spawn point, turning at ledges and walls. Goes to Alert when the player is detected. |
| **Alert** | Stops, faces the player, shows the `!` effect (`CombatFx.Alert`) for `_alertTime`, then `DecideState()`. |
| **ReturnHome** | Walks back to the spawn x at `_returnSpeedMultiplier`. Re-engages if the player is seen again. At home (or blocked for 2 s) it calms down and, with `_resetWhenHome`, refills health and posture. |
| **Attack** | Runs one `EnemyAttack` through `AttackSequence`: **Windup** (tint pulse + glint FX, `<name>_windup` clip) → **Active** (hit, `<name>` clip) → **Recovery** (`<name>_recover` clip). Leaving early (stun) cancels it. Cooldown starts on exit either way. |
| **Stunned** | No decisions; knockback velocity plays out. Ends after the timer unless posture is broken. |

Subclass contract:
- `protected abstract IState DecideState()`: chooses what to do whenever a shared state hands back control.
- `OnAttackPhase(attack, phase)`: hook for projectile spawns and effects.
- `OnStunned()`: cleanup when interrupted (e.g. drop what's carried).
- `Patrol` property: the "calm down" state. It returns ReturnHome while the enemy is aggro and plain Patrol otherwise, so `ChangeState(Patrol)` in subclasses always walks home first.
- Helpers: `PlayerDetected` / `PlayerLost` (see Perception), `InTerritory(point)`, `InAttackRange`, `CanWalk` (ledge + wall raycasts on `_groundLayer`, and never further out of the territory), `Walk`, `Face`, `FacePlayer`, `StartAttack`, `PlayAnim`.

### Perception & territory

Hollow Knight-style: an enemy guards a **territory** (`_territoryExtents`, a half-size box around its spawn point, default 8 × 3). It only hunts the player inside it and never walks out of it. The rules live in the pure class `AI/Awareness` (tested in `AiCoreTests`).

- **Seeing** (checked every Update): the player is targetable and inside the territory, within `_detectionRange` (× `_loseInterestMultiplier` once aggro), within `_sightHeight` vertically (default 2.5, so no chasing someone on another floor), and, with `_needsLineOfSight`, a `Linecast` on `_groundLayer` from the eye to the player is clear.
- **Facing:** while calm, an enemy can't see the player behind it unless they're within `_hearingRange` (1.5). Once aggro it tracks them in any direction.
- **Provoked:** being hit or parried by the player while they are in the territory counts as seeing them.
- **Detected** = aggro, player in territory, and seen within the last `_memoryTime` seconds (1.5). Otherwise the enemy is "lost" and walks home.
- **Reset:** when home, `Awareness.Calm()`; health and posture refill if `_resetWhenHome`.
- Gizmos: cyan box = territory, red box = detection range × sight height.

### EnemyAttack (data)

| Field | Meaning |
|---|---|
| `Name` | Attack id and animation clip prefix |
| `Kind` | `Body` (contact during Active is the attack), `Melee` (hitbox box in front, hits once), `Projectile` (subclass spawns on Active) |
| `Unblockable` | Red telegraph; `DamageInfo.Parryable = false` |
| `Range` | Horizontal start distance |
| `Windup` / `Active` / `Recovery` / `Cooldown` | Timeline (s) |
| `Damage`, `Knockback` | Applied to the player |
| `LungeSpeed` | Forward speed during Active (never off a ledge) |
| `HitboxOffset`, `HitboxSize` | Melee box, x mirrored by facing |

Telegraph language: **gold glint / yellow pulse = parryable**, **red glint / red pulse = unblockable, dodge**.

### Base `Enemy` (unchanged behaviour from Phase 2/3)
Pass-through with overlap contact damage ([ADR 0004](../Decisions/0004-contact-damage.md)); posture, break, finisher and `OnParried` ([Combat](Combat.md)); tint priority hit flash > broken > telegraph. Enemies implement `IParryReceiver`. `Die()` publishes `EnemyDefeatedEvent` and leaves `DeathFx` remains (knocked away, burned to ash, crumbling; bosses smoulder and collapse).

### AI pass (5.6)
- **No pacing in place:** walking towards Mira goes through `Approach`. If a ledge or wall blocks the way for `_giveUpAfter` (1.6 s), the enemy gives up and goes home. It then ignores her by sight for 3 s (`Awareness.GiveUp`); hitting it still provokes.
- **No jitter:** spacing archetypes use `AI/Spacing` (pure, hysteresis, `EnemyAITests`). `FacePlayer` has a 0.3 deadzone.
- **Patrol pauses:** an enemy stops for 0.5–1.3 s at each end of its beat.
- **Evade:** `EvadeChance` (hound 0.3, trapper 0.45, gunner 0.5) gives a hop back from Mira's swing when she is close and facing it. It has a cooldown and never hops into a pit (`HasFloorAt`).
- **Counter:** after `CounterAfterHits` (3) hits within 1.4 s, the enemy shrugs off the stagger and starts its `CounterAttack` (hound lunge, trapper club, gunner's unblockable blast). Mashing gets punished; parrying or dodging the counter works.
- **Hound:** while its lunge recharges, it prowls 1.6–2.8 units away instead of standing on Mira. It sometimes hesitates 0.2–0.5 s (a growl) before lunging.

## Archetypes

| | Hound | Trapper | Gunner |
|---|---|---|---|
| HP / posture | 3 / 80 | 5 / 100 | 4 / 100 |
| Detection | 6 | 8 | 9 |
| States | Patrol, Chase | Patrol, Engage, Grab, Carry | Patrol, Engage |
| Attacks | **Lunge** (Body, 2.2 range, 0.55/0.22/0.6, cd 1.2, 1 dmg, speed 10) | **Throw** net (Projectile, 8, 0.6/0.25/0.5, cd 2.2) · **Club** (Melee, 1.5, 0.4/0.15/0.45, cd 1) | **Shoot** pellet (Projectile, 9, 0.6/0.2/0.5, cd 1.8) · **Blast** (Melee, **unblockable**, 2.2, 0.75/0.2/0.9, cd 3, 2 dmg) |
| Spacing | Runs at the player (speed 5) | Keeps 3–6 units | Keeps 4.5–7.5, retreats faster when close |

**Trapper.** Net throws are ballistic lobs (`Ballistics.LaunchVelocity`) at Mira or, with 40 % chance when in range, at the dragon. A net that lands on Mira roots her (see [Player](Player.md)); parried perfectly it's lobbed back and entangles him (1.5 s stun, 30 posture). When the dragon is netted nearby he walks over (**Grab**), picks it up onto his back shoulder (`CarryPoint`) and walks away from Mira (**Carry**, speed 1.6). Any stun or death drops it (still netted).

**Gunner.** Pellets aim at Mira's centre (never backwards). Perfect parry reflects them (×1.4 speed) into enemies for 1 damage + 35 posture. Up close he braces for the red **Blast** (cone FX, 2.4 × 1.2 hitbox); dash through it (i-frames) or leave the box, then punish the 0.9 s recovery.

**Hound.** The Phase 3 `PatrolEnemy` (same script GUID) reworked on the framework, with hound art.

### Phase 7 enemies

| | Shellback | Cave bat | Cinder spitter |
|---|---|---|---|
| Biome / tile | Forest, Gloom (`s`) | Gloom (`v`, hangs from the ceiling) | Cinder (`c`) |
| HP / posture | 6 / 120 | 2 / 40 | 4 / 70 |
| Attacks | **Ram** (Body, 3.5, 0.75/0.45/0.8, cd 1.8, lunge 8) | **Swoop** (Body, 4.5, 0.6/0.5/0.6, cd 1.6) | **Spit** lava blob (Projectile, lobbed, 10, cd 2.2) · **Burst** (Melee, **unblockable**, 1.8, 2 dmg) |
| Trick | Shell blocks frontal sword hits (not fire). A perfect parry flips it on its back (2.2 s) | Roosts until Mira comes near; flies (`Flies`) | Stationary; parried blobs fly back |

Bosses: see [Bosses](Bosses.md).

## Prefabs and setup
`Assets/_Project/Prefabs/{Hound,Trapper,Gunner}.prefab`, generated by **Emberway → Setup → Phase 4 Enemies & Dragon** (`Editor/EnemySetupTool.cs`): `SpriteRenderer` (order 3), `SpriteAnimator` + `SpriteAnimationSet`, dynamic `Rigidbody2D` (gravity 2, rotation frozen), `BoxCollider2D` with its bottom on the feet, `HealthComponent`, `PostureComponent`, the enemy script, tag `Enemy`. Rerunning rebuilds the prefabs.

## Adding an archetype
1. Derive from `Enemy`; declare `EnemyAttack` fields; build your states in `Awake` (after `base.Awake()`).
2. Implement `DecideState()`; start attacks with `StartAttack(attack)`; spawn projectiles in `OnAttackPhase`.
3. Add its art and a clip table + prefab entry in `EnemySetupTool` (Phase 7+ creatures: `BossSetupTool`).
