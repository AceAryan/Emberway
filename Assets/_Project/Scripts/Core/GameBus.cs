public struct PlayerDiedEvent { }
public struct PlayerRespawnedEvent { }
public struct PlayerHealthChangedEvent { public int Current; public int Max; }
public struct CheckpointReachedEvent { public int CheckpointIndex; }
public struct GameCompletedEvent { }
public struct CollectiblePickedUpEvent { public string CollectibleID; }
