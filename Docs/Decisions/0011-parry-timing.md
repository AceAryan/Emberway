# 0011 — Parry timing: fixed-lead telegraph, re-arm instead of lockout

**Status:** Accepted (Phase 5.5), supersedes the Phase 3 whiff cooldown

## Context
Playtesting: "I can't get parry timing, it's unrefined." Causes:
1. The glint appeared at the **start** of each windup, and windups vary (0.4–0.75 s), so the cue said nothing about *when* to press.
2. A press on the cue whiffed, and the whiff lockout (0.3 s window + 0.25 s cooldown) then covered exactly the moment the hit landed.

## Decision
- Telegraph in two beats: a slow tint build-up from windup start, then the glint (sprite + sound) a **fixed** `GlintLead` before Active (melee 0.3 s, body 0.22 s, projectile 0.15 s). Reacting to the glint (~0.2 s) lands in the perfect window for every attack.
- Timing rules move into the pure, tested `ParryTimer`: perfect window 0.16 s (was 0.12); a new press is allowed 0.15 s after the last (no lockout); each recent whiff shrinks the perfect window by 0.04 s (min 0.06), so mashing yields imperfect parries at best; success clears the penalty. Presses during a dash are buffered for 0.1 s.

## Consequences
- Timing is learnable and consistent across enemies; difficulty is tuned per attack via `GlintLead`, windup and the window sizes.
- Mashing is discouraged by reward (no perfects) rather than punished by lockout.
