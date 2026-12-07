// What an enemy knows about the player. Pure C# (testable).
//
//   Calm   - only notices the player by SEEING them (range, height, line of sight, territory).
//   Aggro  - once noticed (or hit), it keeps hunting for MemoryTime after losing sight,
//            so ducking behind a crate for a moment doesn't reset it.
// Leaving the enemy's territory ends it at once (Hollow Knight-style: enemies guard an area).
public class Awareness
{
    private readonly float _memoryTime;
    private float _lastSeenTime = float.NegativeInfinity;

    public bool IsAggro { get; private set; }

    public Awareness(float memoryTime)
    {
        _memoryTime = memoryTime;
    }

    // Call every frame with whether the enemy can currently see the player.
    public void Update(float now, bool canSee)
    {
        if (!canSee) return;
        _lastSeenTime = now;
        IsAggro = true;
    }

    // Got hit by the player: turns to fight even if it never saw them.
    public void Provoke(float now)
    {
        _lastSeenTime = now;
        IsAggro = true;
    }

    // Is the player currently being hunted?
    public bool IsAware(float now, bool playerInTerritory)
    {
        return IsAggro && playerInTerritory && now - _lastSeenTime <= _memoryTime;
    }

    // Gave up (back home): forget everything.
    public void Calm()
    {
        IsAggro = false;
        _lastSeenTime = float.NegativeInfinity;
    }
}
