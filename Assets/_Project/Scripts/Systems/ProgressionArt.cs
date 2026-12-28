using UnityEngine;

// Phase 6 sprites used from code (pickups, fireball, HUD icons, grown dragon animations), in one asset:
// Assets/_Project/Resources/ProgressionArt.asset, filled by Emberway > Setup > Phase 6 Progression.
// Same idea as CombatFx: no Inspector wiring needed in scenes.
[CreateAssetMenu(fileName = "ProgressionArt", menuName = "Emberway/Progression Art")]
public class ProgressionArt : ScriptableObject
{
    [Header("Abilities")]
    public Sprite[] Fireball;
    public Sprite[] FireBurst;
    public Sprite[] Wings;

    [Header("Pickups")]
    public Sprite[] Spark;
    public Sprite[] Shard;
    public Sprite[] Shrine;
    public Sprite[] ShrineSpent;
    public Sprite[] Cache;
    public Sprite[] Bramble;
    public Sprite[] BrambleBurn;

    [Header("HUD")]
    public Sprite SparkIcon;
    public Sprite[] ShardIcons;        // 0..4 quarters filled

    [Header("Dragon stages (1 = baby, set on the prefab)")]
    public SpriteAnimationSet DragonHop;
    public SpriteAnimationSet DragonFlutter;

    private static ProgressionArt _instance;

    public static ProgressionArt Instance
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<ProgressionArt>("ProgressionArt");
            return _instance;
        }
    }
}
