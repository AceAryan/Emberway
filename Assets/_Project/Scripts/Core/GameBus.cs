using UnityEngine;

public struct PlayerDiedEvent { }
public struct PlayerRespawnedEvent { }
public struct PlayerHealthChangedEvent { public int Current; public int Max; public int Recoverable; }
public struct EmberChangedEvent { public int Current; public int Max; }
public struct ParryEvent { public bool Perfect; public Vector2 Position; }
public struct CheckpointReachedEvent { public int CheckpointIndex; }
public struct GameCompletedEvent { }
public struct CollectiblePickedUpEvent { public string CollectibleID; }
