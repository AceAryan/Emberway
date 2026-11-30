# 0004 — Player and enemies pass through each other; contact deals damage

**Status:** Accepted (Phase 2)

## Context
Player and enemy bodies were both dynamic Rigidbody2D colliders, so they pushed each other. That conflicts with dash-as-dodge (dashing *through* enemies) and makes contact damage depend on collision callbacks, which stop firing while bodies rest against each other.

## Decision
- Each enemy ignores physics collisions between its body collider and the player's body collider (`Physics2D.IgnoreCollision` in `Enemy.Awake`).
- Contact damage is a per-physics-step overlap test (`Collider2D.Distance(...).isOverlapped`) in `Enemy.FixedUpdate`.
- Whether a hit lands is decided by the receiver (`PlayerController.IsInvulnerable`: post-hit window, dash, respawn).
- The player's `AttackHitbox` (a trigger on a child object) is unaffected and still hits enemies.

## Consequences
- Dashing through enemies works with no extra code, and enemies can't body-block or push the player.
- Damage frequency is governed by player i-frames, not by collision events.
- Overlap tests run per enemy per physics step, which is negligible at expected enemy counts.
- Enemies spawned later must run `Enemy.Awake` (true for any `Enemy` subclass).
