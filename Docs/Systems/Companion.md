# Companion (baby dragon)

`Scripts/Entities/Companion/DragonCompanion.cs` · prefab `Assets/_Project/Prefabs/BabyDragon.prefab`

Stage 1 ("walker") of the dragon from [Story](../Story.md). Not an `Entity`: no health, can't be damaged. Abilities arrive with Phase 6.

## States

```mermaid
stateDiagram-v2
    [*] --> Follow
    Follow --> Cheer: perfect parry / enemy defeated
    Cheer --> Follow: animation done
    Follow --> Netted: trapper net hits it
    Cheer --> Netted
    Netted --> Carried: trapper picks it up
    Carried --> Netted: trapper stunned / killed (Drop)
    Netted --> Cheer: Mira hits the net (Strike)
    Carried --> Cheer: Mira hits the net
    Netted --> Follow: Mira respawns
    Carried --> Follow: Mira respawns
```

| State | Behaviour |
|---|---|
| Follow | Targets a spot `_followDistance` (1.2) from Mira **on the side it's already on**. Walks (3.5) or runs (9, beyond 3 units). Teleports behind Mira (poof) when farther than 10 units or stuck for 1.2 s (blocked, at a ledge, or Mira > 1.5 units above), only while Mira is grounded. |
| Cheer | One-shot hop + sparkle. Cooldown 0.5 s. |
| Netted | Struggle animation under a net overlay; falls if dropped mid-air. Publishes `DragonCapturedEvent { Captured = true }`. |
| Carried | Snapped to the carrier's `CarryPoint` every physics step, drawn one sorting order behind him. |

## Movement
Kinematic `Rigidbody2D` + trigger `BoxCollider2D`: it never pushes or blocks. Each physics step `Step(vx)`:
- horizontal move only when grounded and not `Blocked` (wall ray, or a drop deeper than ~1 unit ahead),
- ground snap by a short downward ray from 0.25 above the feet (climbs small steps), else gravity 35 (max fall 15).

## Interfaces
- `INettable.TryNet` — trapper net (only from Follow/Cheer).
- `IStrikeable.Strike` — Mira's `AttackHitbox`; frees it when caught (`DragonCapturedEvent { Captured = false }`).
- `TryPickUp(carrier, carryPoint)` / `Drop(carrier)` — used by `TrapperEnemy`.
- `DragonCompanion.Active` — the scene's dragon, for enemy targeting.

- `JoinPlayer()` — freed if caught, teleported next to Mira, Follow (room changes, respawn).
- `MakeCaptive(position)` — story: placed in the Netted state at a `DragonCaptiveSpot`.

Events consumed: `ParryEvent` (perfect → cheer), `EnemyDefeatedEvent` (cheer), `PlayerRespawnedEvent` (`JoinPlayer`, unless it is already following next to Mira).

## Story gate (Phase 5)
`CompanionDirector` (Core) keeps the dragon inactive until it is rescued from the hunters' Clearing (flag `dragon_rescued`), places it captive at the room's `DragonCaptiveSpot`, and calls `JoinPlayer` on every room entry afterwards. While a hunter in that room is alive, `NetLocked` makes `Strike` refuse (Alert notice, throttled to every 3 s). See [World](World.md).

## Presence (Phase 5.5)
- An ember glow `Light2D` (radius 2.6, flicker) is added in `Awake`, so the dragon lights up dark rooms.
- Sounds: idle `dragon_chirp`, `dragon_cheer`, a repeating positional `dragon_cry` while netted (find it by ear), `net_cut` + `freed` on release.
