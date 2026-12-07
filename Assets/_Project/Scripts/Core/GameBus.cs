using UnityEngine;

public struct PlayerDiedEvent { }
public struct PlayerRespawnedEvent { }
public struct PlayerHealthChangedEvent { public int Current; public int Max; public int Recoverable; }
public struct EmberChangedEvent { public int Current; public int Max; }
public struct ParryEvent { public bool Perfect; public Vector2 Position; }
public struct CheckpointReachedEvent { public int CheckpointIndex; }
public struct GameCompletedEvent { }
public struct CollectiblePickedUpEvent { public string CollectibleID; }
public struct EnemyDefeatedEvent { public Vector2 Position; }
public struct DragonCapturedEvent { public bool Captured; public Vector2 Position; }   // Captured = false: freed
