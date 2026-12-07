# Notices & hints

## Notices (`UI/Notice`, `UI/NoticeHUD`)
Text shown on screen instead of on signposts. `Notice.Show(text, style, duration)` publishes `NoticeEvent`; `NoticeHUD` (self-creating overlay canvas, sorting 900, unscaled time) shows one notice per style, queues the rest, ignores duplicates, and plays a chime.

| Style | Where | Use |
|---|---|---|
| `Tutorial` | bottom, framed | controls |
| `Story` | upper third, italic, unframed | narration / thoughts |
| `Hint` | top, framed, "HINT" title | stuck-player help (replaces the current one) |
| `Alert` | centre, bold | short warnings ("The net won't give...") (replaces the current one) |

Default duration: base (Alert 1.6 s, Story 3 s, else 2.5 s) + 1 s per 16 characters.

**In rooms:** `notice N: text` in a layout + digit `N` in the grid → `NoticeZone` (3×6 trigger). Shown once per play session per room/zone. Prefix `~` = Story, `!` = Alert.

## Hints (`Systems/HintBook`, `World/HintDirector`)
- `StuckTimer` (pure): first hint after **300 s** without progress, then every 120 s.
- Progress = first visit to a room, resting at a hearth, `HuntersDefeatedEvent`, freeing the dragon.
- Only *play* time counts: paused, fading, cutscenes and locked control don't.
- `HintBook.Next(SaveData, HintContext)` (pure): objectives in story order (reach Forest_01 … Clearing, defeat the hunters, cut the net, leave with the dragon); the first unfinished one gives the hint. `HintContext` carries live facts from `CompanionDirector` (`DragonHere`, `Guards`).
- `HintDirector` is added to the World object by `WorldManager`. `ShowHint()` can be called directly (debug).

Tests: `HintTests`, `WorldTests` (notice parsing).
