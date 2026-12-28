# 0016 — Parry late grace: hold a parryable hit for 80 ms

**Status:** accepted (5.6 Polish)

## Context
Playtesting: the parry "doesn't click". Causes found:
- The judgement counted only presses *before* the hit. Players react to the impact itself, and input/display latency (≈ 50–100 ms) pushes many correct-feeling presses just past it: they took full damage.
- Projectile cues fired when the shot was *fired*, so the real timing depended on distance.
- A perfect parry had little more feedback than a hit.

Reference points: Sekiro's deflect window ≈ 0.2 s; Nine Sols ≈ 0.13 s perfect plus a 0.5 s imprecise fallback; the Expedition 33 team (GDC 2026) leaned on audio cues to make parry timing learnable.

## Decision
- `PlayerController.TakeDamage`: a parryable hit that arrives with no window open, while a parry could start, is **held** for `ParryTimer.LateGrace` (0.08 s). Re-deliveries from the same attacker (melee and projectiles check every physics step) return "not landed" until then. A press inside the grace resolves it as a **perfect** parry (`ParryTimer.ResolveLate`); otherwise it lands (on re-delivery, or from `Update` 0.03 s later). Dashing out during the grace still dodges.
- Perfect window 0.16 → 0.2 s, total window 0.3 → 0.4 s.
- Shots carry their own glint, timed to their arrival.
- Big, layered feedback (`ParryFeedback`) and an optional timing ring with early/late labels.

## Consequences
- Damage from parryable attacks lands up to ~0.1 s later than contact. At 60 fps that is 5–6 frames, hidden by the hit-stop and knockback.
- A different attack arriving during the grace makes the held one land first (no stacking).
- `ParryTimer` stays pure and tested (`LatePress_IsPerfect_AndRearms`, `LateGrace_NotOfferedWhileReArming`).
