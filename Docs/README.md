# Emberway — Technical Documentation

Emberway is a 2D action-platformer with metroidvania structure, built in Unity 6.3 LTS (2D URP). This folder documents the game's architecture, systems and design decisions.

| Document | Contents |
|---|---|
| [Story](Story.md) | Premise, structure, characters, progression |
| [Roadmap](Roadmap.md) | Development phases and status |
| [Architecture](Architecture.md) | System overview, data flow, conventions |
| [Changelog](Changelog.md) | Changes per phase |
| **Systems** | |
| [Event Bus](Systems/EventBus.md) | Global typed publish/subscribe |
| [Game Manager](Systems/GameManager.md) | Top-level game state machine |
| [Entities & Health](Systems/Entities.md) | Entity hierarchy, health and death flow |
| [Player](Systems/Player.md) | Movement, input, state machine, attack |
| [Enemies](Systems/Enemies.md) | Enemy AI framework (state machine, attacks) and archetypes |
| [Companion](Systems/Companion.md) | Baby dragon follow AI, capture and rescue |
| [World](Systems/World.md) | Rooms, doors, hearths, hazards, death & respawn, room layouts |
| [Save System](Systems/SaveSystem.md) | Save data, JSON files, versioning |
| [Camera](Systems/Camera.md) | Cinemachine follow camera and setup tool |
| [Combat](Systems/Combat.md) | Damage model, combo, hurt/i-frames, contact damage, respawn, parry, posture, hit-stop, HUD |
| [Art Pipeline](Systems/ArtPipeline.md) | Code-generated pixel art, specs, asset replacement |
| [Audio](Systems/Audio.md) | Synthesized sounds, AudioManager, directional 2D mixing |
| [Presentation](Systems/Presentation.md) | 2D lighting, parallax backdrops, decor, ambient particles |
| [Notices & hints](Systems/Notices.md) | On-screen notices, notice zones, stuck-player hints |
| [Cutscenes](Systems/Cutscenes.md) | Storybook cutscene scripts, player and triggers |
| [Progression](Systems/Progression.md) | Abilities, sparks, skill tree, heart shards, dragon stages |
| [Bosses](Systems/Bosses.md) | Boss framework, arenas, the three bosses, player guard |
| [Menus, saves and the map](Systems/Menus.md) | Title, save slots, pause, settings, rebinding, world map, fast travel |
| [Dialogue and the ending](Systems/Dialogue.md) | Conversations with portraits, talk zones, story cutscenes, the finale and credits |
| [New Game+ and release](Systems/NewGamePlus.md) | The memento, NG+ rules and remix enemies, release build, performance |
| [Playtest checklist](Playtest.md) | What to check before a release build |
| **Decisions** | |
| [0001 — Event bus for cross-system communication](Decisions/0001-event-bus.md) | |
| [0002 — Inheritance for entities, composition for capabilities](Decisions/0002-entity-hierarchy.md) | |
| [0003 — Single source of truth for death](Decisions/0003-death-flow.md) | |
| [0004 — Pass-through bodies, contact damage](Decisions/0004-contact-damage.md) | |
| [0005 — Gameplay rules as plain C# classes](Decisions/0005-pure-rule-classes.md) | |
| [0006 — Code-driven sprite animation for AI characters](Decisions/0006-code-driven-sprite-animation.md) | |
| [0007 — Enemy AI as a plain state machine](Decisions/0007-enemy-state-machine.md) | |
| [0008 — One scene per room next to a persistent Core](Decisions/0008-scene-per-room.md) | |
| [0009 — JSON save files with atomic writes](Decisions/0009-json-save-files.md) | |
| [0010 — Synthesized audio with hand-made 2D spatial mixing](Decisions/0010-synthesized-audio.md) | |
| [0011 — Parry timing: fixed-lead telegraph, re-arm instead of lockout](Decisions/0011-parry-timing.md) | |
| [0012 — Cutscenes as scripted illustrated stills](Decisions/0012-still-cutscenes.md) | |
| [0013 — Progression data as code catalogs](Decisions/0013-data-in-code-catalogs.md) | |
| [0014 — Bosses are enemies inside an arena](Decisions/0014-bosses-are-enemies-in-arenas.md) | |
| [0015 — A title scene that loads Core fresh for each session](Decisions/0015-title-scene-reloads-core.md) | |
