# 0014 — Bosses are enemies inside an arena

**Status:** accepted (Phase 7)

## Context
Bosses need phases, intros, door sealing, a HUD and rewards. The forest boss is a group (the returning hunters), the others are single creatures, one of which flies.

## Decision
- `Boss` derives from `Enemy` and reuses its state machine, attacks (`EnemyAttack`), posture, telegraphs and finishers. Boss-only behaviour (dormant, roar, phases) sits in `Boss`.
- The **fight** (engage, seal, HUD, victory, rewards) lives in `BossArena`, a room component configured by the builder. Any enemy can fight in an arena through `Enemy.JoinArena`, which is how the hunters become a boss without new classes.
- Flying is an `Enemy` feature (`Flies`), not a subclass, because `Boss` already takes the inheritance slot.
- Phase thresholds and the boss catalog are pure classes with tests.

## Consequences
- New regular enemies and bosses share one framework and tooling.
- A death resets the fight for free (the room reloads from the hearth).
- `Enemy` grows a few virtual hooks (`HitStunScale`, `ParryStunScale`, `AttackMotion`, `StunnedClip`).
