# 0007 — Enemy AI as a plain state machine with shared base states

**Status:** Accepted (Phase 4)

## Context
The Phase 3 `PatrolEnemy` managed patrol, chase and a three-phase attack with an enum, timers and early returns inside `Update`. Phase 4 adds enemies with several attacks, spacing behaviour, projectile timing and a grab/carry routine. Growing the enum approach per enemy would duplicate the attack timeline, telegraphing and stun cancelling in every archetype.

## Decision
- A pure C# `StateMachine` with `IState` (`Enter`/`Tick`/`FixedTick`/`Exit`) and a `State<TOwner>` base (`Scripts/AI`).
- `Enemy` owns the machine and three shared states: **Patrol**, **Attack** (drives an `EnemyAttack` through the pure `AttackSequence`) and **Stunned**. Archetypes add their own states as nested classes and implement `DecideState()`, called whenever a shared state hands back control.
- Attacks are serialized data (`EnemyAttack`), so timings are tuned in the Inspector and one Attack state serves every enemy.
- Interruption is structural: entering Stunned exits Attack, whose `Exit` cancels the sequence, clears the telegraph and starts the cooldown.

## Alternatives considered
- **Behaviour trees:** more flexible for large decision spaces but heavier to build and debug; our enemies have a handful of modes.
- **Animator as state machine (StateMachineBehaviours):** couples AI to the animation asset and is hard to test.

## Consequences
- `StateMachine` and `AttackSequence` are unit-tested (`AiCoreTests`).
- Nested states access private enemy fields: concise, but tied to their enemy (acceptable: states aren't shared across archetypes, the shared ones live in `Enemy`).
- Bosses (Phase 7) can reuse the same machine with phase-specific state sets.
