using UnityEngine;

public struct PlayerDiedEvent { }
public struct PlayerRespawnedEvent { }
public struct PlayerHealthChangedEvent { public int Current; public int Max; public int Recoverable; }
public struct EmberChangedEvent { public int Current; public int Max; }
public struct ParryEvent { public bool Perfect; public Vector2 Position; }
public struct BossEngagedEvent { public string BossId; }        // Phase 7: arena sealed, fight on
public struct BossDefeatedEvent { public string BossId; }
public struct PlayerGuardChangedEvent { public float Normalized; public bool Broken; }   // Phase 7: Mira's guard (posture)
public struct RoomEnteredEvent { public string RoomId; public bool FirstVisit; }     // Phase 5: after a room loaded and Mira is placed
public struct HearthRestedEvent { public string HearthId; public string RoomId; }  // rested + saved (replaces CheckpointReachedEvent)
public struct GameSavedEvent { }
public struct GameCompletedEvent { }
public struct CollectiblePickedUpEvent { public string CollectibleID; }
public struct EnemyDefeatedEvent { public Vector2 Position; public Enemy Enemy; }
public struct DragonCapturedEvent { public bool Captured; public Vector2 Position; }   // Captured = false: freed
public struct NoticeEvent { public string Text; public NoticeStyle Style; public float Duration; }       // on-screen message (UI/NoticeHUD)
public struct HuntersDefeatedEvent { public string RoomId; }                                            // last hunter guarding the dragon fell

// ---- Phase 6: progression ----
public struct ProgressionChangedEvent { }                                         // skills, abilities, shards or stage changed: re-read PlayerStats
public struct SparksChangedEvent { public int Total; public int Delta; }
public struct AbilityGrantedEvent { public Ability Ability; }
public struct DragonEvolvedEvent { public int Stage; }
