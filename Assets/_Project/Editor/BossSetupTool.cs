using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Editor-only: Emberway > Setup > Phase 7 Bosses & Biomes (also run by World > Rebuild Rooms)
//   1. Animation sets for the biome enemies and bosses
//   2. Prefabs: Shellback, CaveBat, CinderSpitter, Gloomwing, AshenWarden (Assets/_Project/Prefabs)
//   3. Resources/BossArt.asset: arena seal + projectiles (read from code at runtime)
public static class BossSetupTool
{
    public const string ShellbackPrefab = EnemySetupTool.PrefabFolder + "/Shellback.prefab";
    public const string CaveBatPrefab = EnemySetupTool.PrefabFolder + "/CaveBat.prefab";
    public const string SpitterPrefab = EnemySetupTool.PrefabFolder + "/CinderSpitter.prefab";
    public const string GloomwingPrefab = EnemySetupTool.PrefabFolder + "/Gloomwing.prefab";
    public const string WardenPrefab = EnemySetupTool.PrefabFolder + "/AshenWarden.prefab";

    private const string ArtPath = "Assets/_Project/Resources/BossArt.asset";
    private const string Sprites = "Assets/Art/Sprites/";
    private const string LitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
    private const int EnemyOrder = 3;

    private const string Sh = "Enemies/Shellback/shellback_", Bt = "Enemies/Bat/bat_", Sp = "Enemies/Spitter/spitter_",
                         Gw = "Enemies/Bosses/gloomwing_", Wd = "Enemies/Bosses/warden_";

    private static readonly (string, string, int, int, float, bool)[] ShellbackClips =
    {
        ("idle", Sh + "idle.png", 0, -1, 3f, true), ("walk", Sh + "walk.png", 0, -1, 6f, true),
        ("ram_windup", Sh + "ram.png", 0, 2, 3f, false), ("ram", Sh + "ram.png", 2, 2, 12f, true),
        ("ram_recover", Sh + "ram.png", 4, 1, 1f, false), ("flipped", Sh + "flipped.png", 0, -1, 6f, true),
    };
    private static readonly (string, string, int, int, float, bool)[] BatClips =
    {
        ("roost", Bt + "roost.png", 0, -1, 1.5f, true), ("idle", Bt + "idle.png", 0, -1, 12f, true),
        ("walk", Bt + "idle.png", 0, -1, 12f, true),
        ("swoop_windup", Bt + "swoop.png", 0, 2, 4f, false), ("swoop", Bt + "swoop.png", 2, 2, 10f, true),
        ("swoop_recover", Bt + "swoop.png", 4, 2, 8f, false),
    };
    private static readonly (string, string, int, int, float, bool)[] SpitterClips =
    {
        ("idle", Sp + "idle.png", 0, -1, 4f, true), ("walk", Sp + "idle.png", 0, -1, 4f, true),
        ("spit_windup", Sp + "spit.png", 0, 2, 3f, false), ("spit", Sp + "spit.png", 2, 2, 10f, false),
        ("spit_recover", Sp + "spit.png", 4, 1, 1f, false),
        ("burst_windup", Sp + "burst.png", 0, 2, 3f, false), ("burst", Sp + "burst.png", 2, 2, 10f, true),
        ("burst_recover", Sp + "burst.png", 4, 1, 1f, false),
    };
    private static readonly (string, string, int, int, float, bool)[] GloomwingClips =
    {
        ("idle", Gw + "idle.png", 0, -1, 9f, true), ("walk", Gw + "idle.png", 0, -1, 9f, true),
        ("roar", Gw + "roar.png", 0, -1, 4f, false),
        ("dive_windup", Gw + "dive.png", 0, 2, 3f, false), ("dive", Gw + "dive.png", 2, 2, 10f, true),
        ("dive_recover", Gw + "dive.png", 4, 2, 5f, false),
        ("volley_windup", Gw + "volley.png", 0, 2, 3f, false), ("volley", Gw + "volley.png", 2, 2, 8f, false),
        ("volley_recover", Gw + "volley.png", 4, 1, 1f, false),
        ("shriek_windup", Gw + "shriek.png", 0, 2, 2.5f, false), ("shriek", Gw + "shriek.png", 2, 2, 10f, true),
        ("shriek_recover", Gw + "shriek.png", 4, 1, 1f, false),
        ("rain_windup", Gw + "volley.png", 0, 2, 2.5f, false), ("rain", Gw + "shriek.png", 2, 2, 10f, true),
        ("rain_recover", Gw + "shriek.png", 4, 1, 1f, false),
        ("fallen", Gw + "fallen.png", 0, -1, 3f, true),
    };
    private static readonly (string, string, int, int, float, bool)[] WardenClips =
    {
        ("idle", Wd + "idle.png", 0, -1, 4f, true), ("walk", Wd + "walk.png", 0, -1, 7f, true),
        ("roar", Wd + "roar.png", 0, -1, 4f, false),
        ("slam_windup", Wd + "slam.png", 0, 2, 2.5f, false), ("slam", Wd + "slam.png", 2, 2, 10f, false),
        ("slam_recover", Wd + "slam.png", 4, 2, 3f, false),
        ("stomp_windup", Wd + "stomp.png", 0, 2, 2.5f, false), ("stomp", Wd + "stomp.png", 2, 2, 8f, false),
        ("stomp_recover", Wd + "stomp.png", 4, 1, 1f, false),
        ("charge_windup", Wd + "charge.png", 0, 2, 3f, false), ("charge", Wd + "charge.png", 2, 2, 10f, true),
        ("charge_recover", Wd + "charge.png", 4, 2, 4f, false),
        ("rain_windup", Wd + "rain.png", 0, 2, 2.5f, false), ("rain", Wd + "rain.png", 2, 2, 6f, false),
        ("rain_recover", Wd + "rain.png", 4, 1, 1f, false),
    };

    private class Spec
    {
        public Vector2 Size, Offset;
        public int Health;
        public float Posture, Bar = 1f, Telegraph = 0.8f, Detection = 7f, Speed = 1.5f, Sight = 2.5f;
        public Vector2 Territory = new Vector2(8f, 3f);
        public bool ShowBar = true;
        public Color? Glow;
        public float GlowRadius = 2f;
        public Vector2 GlowOffset;
    }

    [MenuItem("Emberway/Setup/Phase 7 Bosses & Biomes")]
    public static void Setup()
    {
        if (EnsureAssets()) Debug.Log("[BossSetupTool] Biome enemies, bosses and BossArt ready.");
    }

    public static bool EnsureAssets()
    {
        if (!FillArt()) return false;
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(LitMaterial);
        Build<ShellbackEnemy>(ShellbackPrefab, "Shellback", EnemySetupTool.BuildSet("Shellback", ShellbackClips), mat, new Spec
        {
            Size = new Vector2(1.1f, 0.62f), Offset = new Vector2(-0.05f, -0.03f), Health = 6, Posture = 120f,
            Bar = 0.75f, Telegraph = 0.6f, Detection = 6f, Speed = 1.1f,
        });
        Build<CaveBatEnemy>(CaveBatPrefab, "CaveBat", EnemySetupTool.BuildSet("CaveBat", BatClips), mat, new Spec
        {
            Size = new Vector2(0.5f, 0.4f), Offset = Vector2.zero, Health = 2, Posture = 40f, Bar = 0.55f, Telegraph = 0.5f,
            Detection = 6f, Speed = 2f, Sight = 6f, Territory = new Vector2(8f, 6f),
        });
        Build<CinderSpitterEnemy>(SpitterPrefab, "CinderSpitter", EnemySetupTool.BuildSet("CinderSpitter", SpitterClips), mat, new Spec
        {
            Size = new Vector2(0.8f, 0.6f), Offset = new Vector2(0f, -0.08f), Health = 4, Posture = 70f, Bar = 0.7f,
            Telegraph = 0.6f, Detection = 9f, Speed = 0f, Sight = 5f,
            Glow = new Color(1f, 0.55f, 0.2f), GlowRadius = 2.2f, GlowOffset = new Vector2(0.1f, 0.2f),
        });
        Build<GloomwingBoss>(GloomwingPrefab, "Gloomwing", EnemySetupTool.BuildSet("Gloomwing", GloomwingClips), mat, new Spec
        {
            Size = new Vector2(1.6f, 1.1f), Offset = new Vector2(0.1f, -0.4f), Health = 40, Posture = 170f, ShowBar = false,
            Telegraph = 1.2f, Detection = 30f, Speed = 0f, Sight = 30f, Territory = new Vector2(40f, 20f),
            Glow = new Color(0.6f, 0.55f, 1f), GlowRadius = 5f, GlowOffset = new Vector2(0f, -0.2f),
        });
        Build<AshenWardenBoss>(WardenPrefab, "AshenWarden", EnemySetupTool.BuildSet("AshenWarden", WardenClips), mat, new Spec
        {
            Size = new Vector2(1.3f, 2f), Offset = new Vector2(-0.05f, -0.34f), Health = 55, Posture = 210f, ShowBar = false,
            Telegraph = 1.5f, Detection = 30f, Speed = 1.6f, Sight = 30f, Territory = new Vector2(40f, 20f),
            Glow = new Color(1f, 0.5f, 0.2f), GlowRadius = 4f, GlowOffset = new Vector2(0.05f, -0.2f),
        });
        AssetDatabase.SaveAssets();
        return true;
    }

    private static bool FillArt()
    {
        var art = AssetDatabase.LoadAssetAtPath<BossArt>(ArtPath);
        if (art == null)
        {
            art = ScriptableObject.CreateInstance<BossArt>();
            AssetDatabase.CreateAsset(art, ArtPath);
        }
        art.Seal = Frames("World/Pickups/pickup_seal.png");
        art.Spore = Frames("Projectiles/proj_spore.png");
        art.LavaBlob = Frames("Projectiles/proj_lava.png");
        art.Rock = Frames("Projectiles/proj_rock.png");
        art.Shockwave = Frames("Projectiles/proj_shockwave.png");
        art.Warning = Frames("Projectiles/proj_warning.png");
        EditorUtility.SetDirty(art);
        if (art.Seal.Length == 0 || art.Spore.Length == 0)
        {
            Debug.LogError("[BossSetupTool] Phase 7 sprites missing. Run python Tools/ArtGen/build.py and let Unity import them.");
            return false;
        }
        return true;
    }

    private static Sprite[] Frames(string path) => CombatSetupTool.LoadFrames(Sprites + path);

    private static void Build<T>(string path, string name, SpriteAnimationSet anims, Material material, Spec s) where T : Enemy
    {
        var go = new GameObject(name) { tag = "Enemy" };
        try
        {
            var sr = go.AddComponent<SpriteRenderer>();
            if (material != null) sr.sharedMaterial = material;
            sr.sortingOrder = EnemyOrder;
            SpriteAnimationSet.Clip idle = anims.Find("idle");
            if (idle != null && idle.Frames.Length > 0) sr.sprite = idle.Frames[0];
            SetObj(go.AddComponent<SpriteAnimator>(), "_set", anims);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 2f;   // flyers switch it off in Awake
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = s.Size;
            box.offset = s.Offset;

            var health = new SerializedObject(go.AddComponent<HealthComponent>());
            health.FindProperty("_maxHealth").intValue = s.Health;
            health.ApplyModifiedPropertiesWithoutUndo();
            var posture = new SerializedObject(go.AddComponent<PostureComponent>());
            posture.FindProperty("_maxPosture").floatValue = s.Posture;
            posture.FindProperty("_barHeight").floatValue = s.Bar;
            posture.FindProperty("_showBar").boolValue = s.ShowBar;
            posture.ApplyModifiedPropertiesWithoutUndo();

            var so = new SerializedObject(go.AddComponent<T>());
            so.FindProperty("_telegraphHeight").floatValue = s.Telegraph;
            so.FindProperty("_detectionRange").floatValue = s.Detection;
            so.FindProperty("_moveSpeed").floatValue = s.Speed;
            so.FindProperty("_patrolDistance").floatValue = 2.5f;
            so.FindProperty("_sightHeight").floatValue = s.Sight;
            so.FindProperty("_territoryExtents").vector2Value = s.Territory;
            so.FindProperty("_groundLayer").intValue = LayerMask.GetMask("Ground");
            so.ApplyModifiedPropertiesWithoutUndo();

            if (s.Glow.HasValue)
            {
                var lightGo = new GameObject("Glow");
                lightGo.transform.SetParent(go.transform, false);
                lightGo.transform.localPosition = s.GlowOffset;
                var light = lightGo.AddComponent<Light2D>();
                light.lightType = Light2D.LightType.Point;
                light.color = s.Glow.Value;
                light.intensity = 0.9f;
                light.pointLightOuterRadius = s.GlowRadius;
                light.pointLightInnerRadius = s.GlowRadius * 0.1f;
                light.falloffIntensity = 0.6f;
            }
            PrefabUtility.SaveAsPrefabAsset(go, path);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    private static void SetObj(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
