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
    private float _ignoreUntil = float.NegativeInfinity;   // gave up on an unreachable player: deaf for a while

    public bool IsAggro { get; private set; }

    public Awareness(float memoryTime)
    {
        _memoryTime = memoryTime;
    }

    // Call every frame with whether the enemy can currently see the player.
    public void Update(float now, bool canSee)
    {
        if (!canSee || now < _ignoreUntil) return;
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

    // Couldn't reach the player: stop hunting and don't notice them again for `seconds` (5.6 AI pass).
    // Getting hit still provokes.
    public void GiveUp(float now, float seconds)
    {
        Calm();
        _ignoreUntil = now + seconds;
    }

    public float LastSeenTime => _lastSeenTime;

    // Gave up (back home): forget everything.
    public void Calm()
    {
        IsAggro = false;
        _lastSeenTime = float.NegativeInfinity;
    }
}
