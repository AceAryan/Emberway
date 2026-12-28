using UnityEngine;

// Phase 7 sprites used from code (arena seal, boss and biome-enemy projectiles), in one asset:
// Assets/_Project/Resources/BossArt.asset, filled by Emberway > Setup > Phase 7 Bosses & Biomes.
[CreateAssetMenu(fileName = "BossArt", menuName = "Emberway/Boss Art")]
public class BossArt : ScriptableObject
{
    public Sprite[] Seal;          // arena door seal, one 1x1 tile, animated
    public Sprite[] Spore;         // Gloomwing's glowing spores
    public Sprite[] LavaBlob;      // cinder spitter's lob
    public Sprite[] Rock;          // falling magma rock (Ashen Warden)
    public Sprite[] Shockwave;     // ground wave (Ashen Warden slam)
    public Sprite[] Warning;       // ground marker where something will fall

    private static BossArt _instance;

    public static BossArt Instance
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<BossArt>("BossArt");
            return _instance;
        }
    }
}
