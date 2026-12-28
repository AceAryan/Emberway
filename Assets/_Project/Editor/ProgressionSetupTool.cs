using UnityEditor;
using UnityEngine;

// Editor-only: Emberway > Setup > Phase 6 Progression (also run by World > Rebuild Rooms)
//   1. Animation sets for the grown dragon (DragonHop, DragonFlutter)
//   2. Resources/ProgressionArt.asset: fireball, pickups, HUD icons, the dragon sets (read from code at runtime)
public static class ProgressionSetupTool
{
    private const string ArtPath = "Assets/_Project/Resources/ProgressionArt.asset";
    private const string Sprites = "Assets/Art/Sprites/";

    private static readonly (string, string, int, int, float, bool)[] HopClips =
    {
        ("idle", "Dragon/dragon_hop_idle.png", 0, -1, 5f, true),
        ("walk", "Dragon/dragon_hop_walk.png", 0, -1, 9f, true),
        ("run", "Dragon/dragon_hop_walk.png", 0, -1, 15f, true),
        ("cheer", "Dragon/dragon_hop_cheer.png", 0, -1, 10f, false),
        ("struggle", "Dragon/dragon_baby_struggle.png", 0, -1, 8f, true),
    };

    private static readonly (string, string, int, int, float, bool)[] FlutterClips =
    {
        ("idle", "Dragon/dragon_flutter_idle.png", 0, -1, 8f, true),
        ("walk", "Dragon/dragon_flutter_walk.png", 0, -1, 12f, true),
        ("run", "Dragon/dragon_flutter_walk.png", 0, -1, 16f, true),
        ("cheer", "Dragon/dragon_flutter_cheer.png", 0, -1, 10f, false),
        ("struggle", "Dragon/dragon_baby_struggle.png", 0, -1, 8f, true),
    };

    [MenuItem("Emberway/Setup/Phase 6 Progression")]
    public static void Setup()
    {
        if (EnsureAssets()) Debug.Log("[ProgressionSetupTool] ProgressionArt and grown-dragon animation sets ready.");
    }

    public static bool EnsureAssets()
    {
        var art = AssetDatabase.LoadAssetAtPath<ProgressionArt>(ArtPath);
        if (art == null)
        {
            art = ScriptableObject.CreateInstance<ProgressionArt>();
            AssetDatabase.CreateAsset(art, ArtPath);
        }
        art.Fireball = Frames("Projectiles/proj_fireball.png");
        art.FireBurst = Frames("FX/fx_fire_burst.png");
        art.Wings = Frames("FX/fx_wings.png");
        art.Spark = Frames("World/Pickups/pickup_spark.png");
        art.Shard = Frames("World/Pickups/pickup_shard.png");
        art.Shrine = Frames("World/Pickups/pickup_shrine.png");
        art.ShrineSpent = Frames("World/Pickups/pickup_shrine_spent.png");
        art.Cache = Frames("World/Pickups/pickup_cache.png");
        art.Bramble = Frames("World/Pickups/pickup_bramble.png");
        art.BrambleBurn = Frames("World/Pickups/pickup_bramble_burn.png");
        Sprite[] icon = Frames("UI/ui_spark.png");
        art.SparkIcon = icon.Length > 0 ? icon[0] : null;
        art.ShardIcons = Frames("UI/ui_shard.png");
        art.DragonHop = EnemySetupTool.BuildSet("DragonHop", HopClips);
        art.DragonFlutter = EnemySetupTool.BuildSet("DragonFlutter", FlutterClips);
        EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssets();

        if (art.Fireball.Length == 0 || art.Spark.Length == 0 || art.SparkIcon == null)
        {
            Debug.LogError("[ProgressionSetupTool] Phase 6 sprites missing. Run python Tools/ArtGen/build.py and let Unity import them.");
            return false;
        }
        return true;
    }

    private static Sprite[] Frames(string path) => CombatSetupTool.LoadFrames(Sprites + path);
}
