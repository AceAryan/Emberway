# 0005 — Gameplay rules as plain C# classes wrapped by MonoBehaviours

**Status:** Accepted (Phase 3)

## Context
Combat rules (posture accumulation and decay, recoverable health, the ember meter) carry the most design-sensitive logic. Inside MonoBehaviours they can only be verified in Play Mode, because `Awake`/`Update` don't run in EditMode tests and constructing components requires GameObjects.

## Decision
Rules live in plain C# classes with no Unity lifecycle: `PostureMeter`, `RecoverableHealth`, `EmberMeter` (`Scripts/Systems`). Time is passed in explicitly (`Tick(deltaTime)`), and outcomes are exposed through return values and C# events. MonoBehaviours (`PostureComponent`, `PlayerController`) own the instances, supply Inspector settings, tick them and connect them to the scene.

## Consequences
- Rules are covered by fast EditMode tests (`CombatMeterTests`) and can also run outside Unity on .NET.
- Tuning still happens in the Inspector through the wrapping component.
- One extra indirection per rule. Reserved for logic with non-trivial state, not simple fields.
