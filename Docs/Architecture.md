# Architecture

## Overview

```mermaid
flowchart LR
    subgraph Core
        EB[EventBus&lt;T&gt;]
        GM[GameManager<br/>GameState FSM]
    end
    subgraph Entities
        E[Entity] --> PC[PlayerController]
        E --> EN[Enemy] --> PE[PatrolEnemy]
        HC[HealthComponent]
    end
    PI[PlayerInput<br/>Send Messages] -->|OnMove / OnJump / OnAttack| PC
    PSM[PlayerStateMachine] -->|reads IsMoving, IsFalling...| PC
    PC -->|enables| AH[AttackHitbox]
    AH -->|TakeDamage| E
    E -->|TakeDamage| HC
    HC -->|Died| E
    PC -->|PlayerDiedEvent| EB
    EB -->|PlayerDiedEvent| GM
```

## Principles

- **Decoupled cross-system communication.** Systems that should not know about each other (gameplay → game flow, UI, audio) communicate through `EventBus<T>`. Event payloads are structs in `Core/GameBus.cs`.
- **Direct references within a system.** Components on the same GameObject (e.g. `Entity` ↔ `HealthComponent`) use direct references and C# events.
- **Inheritance for identity, composition for capabilities.** `Entity` subclasses define *what* something is; components such as `HealthComponent` define *what it can do* (see [ADR 0002](Decisions/0002-entity-hierarchy.md)).
- **Rules as plain C# classes.** Stateful gameplay rules (posture, recoverable health, ember) are plain classes wrapped by MonoBehaviours, so they're unit-testable ([ADR 0005](Decisions/0005-pure-rule-classes.md)).
- **Explicit state machines.** Game flow (`GameManager`) and player state (`PlayerStateMachine`) use enum FSMs with `OnEnter` / `OnExit` hooks. State changes are never triggered from inside `OnEnter`.

## Project layout

| Path | Contents |
|---|---|
| `Assets/_Project/Scripts/Core` | EventBus, event definitions, GameManager |
| `Assets/_Project/Scripts/Components` | Reusable capability components |
| `Assets/_Project/Scripts/Entities` | Entity hierarchy: Player, Enemies |
| `Assets/_Project/Scripts/Systems` | Gameplay systems (combat hitboxes, attack steps, …) |
| `Assets/_Project/Scripts/UI` | HUD scripts |
| `Assets/_Project/Editor` | Editor-only tools (menu items) |
| `Assets/_Project/Resources` | Assets loaded by name at runtime (`CombatFx`) |
| `Assets/_Project/Tests/EditMode` | NUnit EditMode tests |
| `Docs/` | This documentation |

## Assemblies

| Assembly | Location | References |
|---|---|---|
| `Emberway` | `Assets/_Project/Scripts` | `Unity.InputSystem`, `UnityEngine.UI` |
| `Emberway.Tests.EditMode` | `Assets/_Project/Tests/EditMode` | `Emberway`, Unity Test Runner, NUnit |
| `Emberway.Editor` (Editor only) | `Assets/_Project/Editor` | `Emberway`, `Unity.Cinemachine`, `UnityEngine.UI` |

New runtime folders under `Scripts/` are included automatically. Code using a new package (e.g. Cinemachine) requires adding that package's assembly to `Emberway.asmdef`.

## Editor tools

| Menu | Script | Purpose |
|---|---|---|
| Emberway → Setup → Player Camera (Cinemachine) | `Editor/CameraSetupTool.cs` | Cinemachine brain + follow camera (+ confiner if `CameraBounds` exists). See [Camera](Systems/Camera.md) |
| Emberway → Setup → Phase 2 Combat (Animations + HUD) | `Editor/CombatSetupTool.cs` | Attack2/Attack3/Hurt clips and Animator wiring, player max health, heart HUD. See [Combat](Systems/Combat.md) |
| Emberway → Setup → Phase 3 Parry & Posture | `Editor/ParrySetupTool.cs` | Parry clip/trigger, `Resources/CombatFx.asset`, recoverable hearts and ember HUD, combo posture values, enemy `PostureComponent`s |
| Emberway → Setup → Build Test Course | `Editor/TestCourseBuilder.cs` | Builds the `TestCourse` verification level (coyote gap, variable-jump steps, dash gap, enemies, tower), with camera bounds. Reruns camera setup and saves the scene. Rerunnable and undoable |

Scene content is created through editor tools using the Unity API rather than by editing scene YAML by hand.

## Conventions

- Private serialized fields: `[SerializeField] private T _camelCase`.
- Tags in use: `Player`, `Enemy`. Layers: `Ground` (ground check).
- Animator parameters: `Speed` (float), `IsGrounded` (bool), `Attack`, `Attack2`, `Attack3`, `Hurt`, `Parry` (triggers).
- Input callbacks are discovered by name (`On<ActionName>(InputValue)`), so renaming an action or method breaks input silently.
- Commits follow Conventional Commits (`feat:`, `fix:`, `docs:`, `test:`).

## Testing

Run via **Window → General → Test Runner → EditMode**. Headless runs require Unity Hub to be running and signed in (license):

```
Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml
```

Components added in EditMode do not receive `Awake()`. Components that need initialization expose a public initializer (e.g. `HealthComponent.ResetHealth()`).
