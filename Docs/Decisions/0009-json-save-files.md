# 0009 — JSON save files with atomic writes

**Status:** Accepted (Phase 5)

## Context
Phase 5 needs persistence: last hearth, lit hearths, story flags (the dragon rescue), visited rooms, and later NG+ ([Story](../Story.md)).

## Decision
- A plain `[Serializable] SaveData` class written as JSON with `JsonUtility` to `Application.persistentDataPath/save_<slot>.json`.
- Writes go to a `.tmp` file first and are swapped in with `File.Replace`, keeping the previous save as `.bak`; reads fall back to the backup if the main file can't be parsed.
- A `Version` field with explicit, stepwise migration; saves from a newer version are rejected rather than guessed at.
- File access (`SaveStore`) and serialization (`SaveSerializer`) are separate from the MonoBehaviour (`GameSession`) and tested in EditMode.

## Alternatives considered
- **PlayerPrefs:** registry/plist storage, size-limited, not meant for game state.
- **BinaryFormatter:** insecure and obsolete in .NET.
- **Newtonsoft JSON:** supports dictionaries and properties, but adds a package; `JsonUtility` covers the current data.

## Consequences
- Data must use public fields and lists (no dictionaries, no properties).
- Saves are human-readable, which helps debugging and players can edit them (acceptable for a single-player game).
