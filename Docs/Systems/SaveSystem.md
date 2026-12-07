# Save System

Phase 5. `Scripts/Save` (data + files, pure C#) and `Scripts/World/GameSession.cs` (runtime owner). Decision: [ADR 0009](../Decisions/0009-json-save-files.md).

## Layers

| Class | Kind | Responsibility |
|---|---|---|
| `SaveData` | `[Serializable]` data | What persists: hearth (room + id), lit hearths, visited rooms, world flags, play time, NG+ level, `Version` |
| `WorldFlags` | constants | Flag names (`DragonRescued = "dragon_rescued"`) |
| `SaveSerializer` | static, pure | `SaveData` ⇄ JSON (`JsonUtility`). Rejects empty/corrupt text and newer versions, migrates older ones, repairs null lists |
| `SaveStore` | class, file IO | `<dir>/save_<slot>.json`. Atomic write (`.tmp` then `File.Replace`, previous file kept as `.bak`). `Read` falls back to `.bak` if the main file is corrupt |
| `GameSession` | MonoBehaviour (Core) | Loads slot 0 on `Awake` from `Application.persistentDataPath`, counts play time, `Save()`, `SetFlag(flag, saveNow = true)`, publishes `GameSavedEvent` |

## When the game saves
- Resting at a hearth (`WorldManager.RestAt`): position and lit hearth.
- Story flags (`GameSession.SetFlag`), e.g. rescuing the dragon.

Room visits are recorded in memory and written with the next save.

## File

```json
{
    "Version": 1,
    "HearthRoom": "Forest_03",
    "HearthId": "forest_03_hearth",
    "LitHearths": ["hut_hearth", "forest_03_hearth"],
    "VisitedRooms": ["Hut", "Forest_01", "Forest_02", "Forest_03"],
    "Flags": ["dragon_rescued"],
    "PlayTime": 412.3,
    "NewGamePlus": 0
}
```

Location: `Application.persistentDataPath` (Windows: `%USERPROFILE%\AppData\LocalLow\<company>\Emberway`). Editor menu: **Emberway → World → Delete Save / Open Save Folder**.

## Versioning
Bump `SaveData.CurrentVersion` when fields change meaning or are removed, and add a step to `SaveSerializer.Migrate`. Fields that are only *added* need no migration: `JsonUtility` leaves them at their defaults. `JsonUtility` can't serialize dictionaries or properties, so use lists and public fields.

## Tests
`WorldTests`: round trip, garbage/future-version rejection, backup fallback, flags. Serializer and store tests use `JsonUtility` (native), so they run in Unity's Test Runner, not out-of-editor.
