using UnityEngine;

// Something that reacts when the player parries a hit it delivered:
// enemies (posture damage, stagger) and projectiles (bounce back / break).
public interface IParryReceiver
{
    void OnParried(bool perfect, float postureDamage, Vector2 parrierPosition);
}

// Something a trapper's net can catch: Mira (rooted) and the baby dragon (captured).
public interface INettable
{
    // Returns true if the net caught it (false: dodging, already caught...).
    bool TryNet(float duration);
}

// Something the player's attack can hit that is NOT an enemy, e.g. the net around the dragon.
public interface IStrikeable
{
    void Strike(Entity attacker);
}

// Phase 6: something fire can burn (bramble gates). Fireballs call Burn on what they touch.
public interface IBurnable
{
    void Burn(Vector2 from);
}
