# 0013 — Progression data as code catalogs, art as Resources assets

**Status:** Accepted (Phase 6)

## Context
The roadmap planned "ScriptableObject-driven data" for skills and abilities. All content is authored by Claude through code and text, and the rules must be unit-testable outside Unity.

## Decision
- Skills and abilities are **static C# catalogs** (`SkillCatalog.All`, `AbilityIds`) consumed by pure rule classes (`SkillTree`, `PlayerStats`).
- Sprites used from code live in one **Resources ScriptableObject** (`ProgressionArt`, like `CombatFx`), filled by an editor setup step. Scenes need no Inspector wiring.
- Save data stores ids (strings), never references.

## Alternatives considered
- **One ScriptableObject per skill:** designer-friendly in the Inspector, but every change needs the editor, assets can't be created by Claude without a Unity run, and tests would need asset loading.

## Consequences
- Adding a skill = one catalog entry + one `PlayerStats` field. Tests catch broken requirements and duplicate ids.
- Balancing requires a code change (acceptable for this project).
