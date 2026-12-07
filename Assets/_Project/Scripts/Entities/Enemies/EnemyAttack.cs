using System;
using UnityEngine;

public enum AttackHitKind
{
    Body,        // the enemy's own body is the weapon during Active (a lunge): touching it = the attack
    Melee,       // a hitbox in front of the enemy, checked during Active (club swing, point-blank blast)
    Projectile,  // the subclass spawns something at the start of Active (net, pellet)
}

// One enemy attack, as DATA: timings, damage, reach. Tuned in the Inspector per enemy.
// The shared AttackState in Enemy runs it: Windup (telegraph) -> Active -> Recovery.
[Serializable]
public class EnemyAttack
{
    [Tooltip("Also the animation clip prefix: <name>_windup, <name>, <name>_recover.")]
    public string Name = "attack";
    public AttackHitKind Kind = AttackHitKind.Melee;
    [Tooltip("Can't be parried (red telegraph): the player must dodge it.")]
    public bool Unblockable;

    [Tooltip("Starts when the target is within this horizontal distance.")]
    [Min(0f)] public float Range = 2f;
    [Min(0f)] public float Windup = 0.5f;
    [Min(0f)] public float Active = 0.2f;
    [Min(0f)] public float Recovery = 0.5f;
    [Tooltip("After the attack (finished or interrupted), it can't be used again for this long.")]
    [Min(0f)] public float Cooldown = 1.5f;

    [Tooltip("The glint flashes this long BEFORE the Active phase: the 'press parry now' cue. Negative = default: " +
             "melee 0.3 s; body 0.22 s (the lunge still has to travel); projectile 0.15 s (the shot itself is the " +
             "main cue). Clamped to the windup.")]
    public float GlintLead = -1f;

    public int Damage = 1;
    public float Knockback = 8f;

    [Tooltip("Body attacks: forward speed during Active (lunge).")]
    public float LungeSpeed;
    [Tooltip("Melee: hitbox centre, in front of the enemy (x is mirrored when facing left).")]
    public Vector2 HitboxOffset = new Vector2(0.8f, 0f);
    public Vector2 HitboxSize = new Vector2(1.2f, 1f);

    public float EffectiveGlintLead => Mathf.Min(Windup, GlintLead >= 0f ? GlintLead : DefaultGlintLead(Kind));

    public static float DefaultGlintLead(AttackHitKind kind) =>
        kind == AttackHitKind.Projectile ? 0.15f : kind == AttackHitKind.Body ? 0.22f : 0.3f;

    [NonSerialized] public float ReadyAt;   // Time.time when the cooldown ends (runtime only)
    public bool IsReady => Time.time >= ReadyAt;
}
