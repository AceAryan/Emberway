using UnityEngine;

// Shared combat effect sprites, stored in one asset: Assets/_Project/Resources/CombatFx.asset
// (created by Emberway > Setup > Phase 3). Loaded from Resources so any script can play effects
// without needing Inspector references:   CombatFx.Play(CombatFx.Instance?.PerfectParry, position);
[CreateAssetMenu(fileName = "CombatFx", menuName = "Emberway/Combat FX")]
public class CombatFx : ScriptableObject
{
    public Sprite[] PerfectParry;
    public Sprite[] ImperfectParry;
    public Sprite[] PostureBreak;
    [Min(1f)] public float Fps = 20f;

    private static CombatFx _instance;

    public static CombatFx Instance
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<CombatFx>("CombatFx");
            return _instance;
        }
    }

    public static void Play(Sprite[] frames, Vector3 position)
    {
        CombatFx fx = Instance;
        OneShotEffect.Spawn(frames, position, fx != null ? fx.Fps : 20f);
    }
}
