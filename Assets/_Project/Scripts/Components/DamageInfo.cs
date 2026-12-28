using UnityEngine;

// Everything a target needs to know about a hit.
// A struct (value type): cheap to create per hit, no garbage.
public struct DamageInfo
{
    public int Amount;
    public Vector2 SourcePosition;   // where the hit came from: knockback pushes AWAY from this point
    public float Knockback;          // knockback speed in units/second (0 = none)

    // Phase 3
    public Entity Source;            // who attacked (null for hazards). A parry punishes the Source.
    public float PostureDamage;      // added to the target's posture meter
    public bool Parryable;           // can the player deflect this? (attacks yes, body contact no)

    // Phase 4
    public IParryReceiver ParryReceiver;   // who reacts to a parry; null = the Source (if it can). Projectiles set themselves.

    // Phase 7
    public bool Fire;                // the dragon's fire (gets past shells, burns)

    public DamageInfo(int amount, Vector2 sourcePosition, float knockback = 0f)
    {
        Amount = amount;
        SourcePosition = sourcePosition;
        Knockback = knockback;
        Source = null;
        PostureDamage = 0f;
        Parryable = false;
        ParryReceiver = null;
        Fire = false;
    }

    // Whoever should react when this hit is parried.
    public IParryReceiver Receiver => ParryReceiver ?? Source as IParryReceiver;

    // +1 if the target is to the right of the source, -1 if to the left.
    public float DirectionTo(Vector2 targetPosition) => targetPosition.x >= SourcePosition.x ? 1f : -1f;
}
