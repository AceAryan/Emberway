using UnityEngine;

// Shared effect and projectile sprites, stored in one asset: Assets/_Project/Resources/CombatFx.asset
// (filled by the Phase 3 and Phase 4 setup tools). Loaded from Resources so any script can play effects
// without needing Inspector references:   CombatFx.Play(CombatFx.Instance?.PerfectParry, position);
[CreateAssetMenu(fileName = "CombatFx", menuName = "Emberway/Combat FX")]
public class CombatFx : ScriptableObject
{
    [Header("Phase 3")]
    public Sprite[] PerfectParry;
    public Sprite[] ImperfectParry;
    public Sprite[] PostureBreak;
    [Min(1f)] public float Fps = 20f;

    [Header("Phase 4: telegraphs and effects")]
    public Sprite[] TelegraphParry;    // gold glint: this attack can be parried
    public Sprite[] TelegraphDanger;   // red glint: unblockable, dodge it
    public Sprite[] Alert;             // "!" when an enemy notices the player
    public Sprite[] Poof;              // smoke puff
    public Sprite[] Sparkle;           // dragon cheer
    public Sprite[] Blast;             // blunderbuss cone, muzzle at the left edge

    [Header("Phase 4: projectiles")]
    public Sprite[] Net;
    public Sprite[] Pellet;
    public Sprite[] NetTrap;           // net draped over a caught target

    private static CombatFx _instance;

    public static CombatFx Instance
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<CombatFx>("CombatFx");
            return _instance;
        }
    }

    public static OneShotEffect Play(Sprite[] frames, Vector3 position, bool flipX = false, Transform follow = null)
    {
        CombatFx fx = Instance;
        return OneShotEffect.Spawn(frames, position, fx != null ? fx.Fps : 20f, 40, flipX, follow);
    }
}
