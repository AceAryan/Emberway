using UnityEngine;

// One hit of a combo. Edited in the Inspector on PlayerController > Combo.
//   Startup  : wind-up before the hitbox turns on (the "tell")
//   Active   : hitbox on (can damage)
//   Recovery : hitbox off, still committed to the attack
// The animation clip for a step should last Startup + Active + Recovery.
[System.Serializable]
public class AttackStep
{
    public string AnimatorTrigger = "Attack";
    public int Damage = 1;
    [Min(0f)] public float Startup = 0.0625f;
    [Min(0.01f)] public float Active = 0.125f;
    [Min(0f)] public float Recovery = 0.0625f;
    [Tooltip("Knockback speed applied to the target (0 = none).")]
    public float Knockback = 2f;
    [Tooltip("Posture damage dealt to the target (Phase 3).")]
    public float PostureDamage = 10f;

    public float TotalDuration => Startup + Active + Recovery;
}
