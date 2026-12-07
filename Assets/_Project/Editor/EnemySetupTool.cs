using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor-only tool: Emberway > Setup > Phase 4 Enemies & Dragon
//  1. SpriteAnimationSet assets (Hound, Trapper, Gunner, Dragon) built from the generated sprite sheets.
//  2. CombatFx: telegraph glints, poof, sparkle, blast, net/pellet projectiles, net trap.
//  3. Prefabs: Hound, Trapper, Gunner, BabyDragon (Assets/_Project/Prefabs). Rebuilt from scratch each run.
//  4. Scene: layered sorting orders, the old box enemy replaced by a Hound, the dragon placed next to Mira,
//     and the test course rebuilt with hound and hunter sections.
// Safe to rerun.
public static class EnemySetupTool
{
    private const string Sprites = "Assets/Art/Sprites/";
    private const string AnimFolder = "Assets/_Project/ScriptableObjects/Animations";
    public const string PrefabFolder = "Assets/_Project/Prefabs";
    public const string HoundPrefab = PrefabFolder + "/Hound.prefab";
    public const string TrapperPrefab = PrefabFolder + "/Trapper.prefab";
    public const string GunnerPrefab = PrefabFolder + "/Gunner.prefab";
    public const string DragonPrefab = PrefabFolder + "/BabyDragon.prefab";
    private const string CombatFxPath = "Assets/_Project/Resources/CombatFx.asset";

    // Sorting orders: ground 0 < enemies 3 < dragon 4 < Mira 5 < projectiles 30 < effects 40.
    private const int EnemyOrder = 3, DragonOrder = 4, PlayerOrder = 5;

    // (clip name, sprite sheet, first frame, frame count (-1 = all), fps, loop)
    private static readonly (string clip, string sheet, int start, int count, float fps, bool loop)[] HoundClips =
    {
        ("idle", "Enemies/Hound/hound_idle.png", 0, -1, 6f, true),
        ("walk", "Enemies/Hound/hound_run.png", 0, -1, 7f, true),
        ("run", "Enemies/Hound/hound_run.png", 0, -1, 12f, true),
        ("lunge_windup", "Enemies/Hound/hound_lunge.png", 0, 2, 4f, false),
        ("lunge", "Enemies/Hound/hound_lunge.png", 2, 2, 10f, true),
        ("lunge_recover", "Enemies/Hound/hound_lunge.png", 4, 2, 5f, false),
    };

    private static readonly (string, string, int, int, float, bool)[] TrapperClips =
    {
        ("idle", "Enemies/Hunters/hunter_trapper_idle.png", 0, -1, 5f, true),
        ("walk", "Enemies/Hunters/hunter_trapper_walk.png", 0, -1, 8f, true),
        ("carry", "Enemies/Hunters/hunter_trapper_carry.png", 0, -1, 7f, true),
        ("throw_windup", "Enemies/Hunters/hunter_trapper_attack.png", 0, 1, 1f, false),
        ("throw", "Enemies/Hunters/hunter_trapper_attack.png", 1, 2, 10f, false),
        ("throw_recover", "Enemies/Hunters/hunter_trapper_attack.png", 3, 1, 1f, false),
        ("club_windup", "Enemies/Hunters/hunter_trapper_club.png", 0, 1, 1f, false),
        ("club", "Enemies/Hunters/hunter_trapper_club.png", 1, 2, 14f, false),
        ("club_recover", "Enemies/Hunters/hunter_trapper_club.png", 3, 1, 1f, false),
    };

    private static readonly (string, string, int, int, float, bool)[] GunnerClips =
    {
        ("idle", "Enemies/Hunters/hunter_gunner_idle.png", 0, -1, 5f, true),
        ("walk", "Enemies/Hunters/hunter_gunner_walk.png", 0, -1, 8f, true),
        ("shoot_windup", "Enemies/Hunters/hunter_gunner_attack.png", 0, 1, 1f, false),
        ("shoot", "Enemies/Hunters/hunter_gunner_attack.png", 1, 2, 12f, false),
        ("shoot_recover", "Enemies/Hunters/hunter_gunner_attack.png", 3, 1, 1f, false),
        ("blast_windup", "Enemies/Hunters/hunter_gunner_blast.png", 0, 2, 3f, false),
        ("blast", "Enemies/Hunters/hunter_gunner_blast.png", 2, 2, 10f, false),
        ("blast_recover", "Enemies/Hunters/hunter_gunner_blast.png", 4, 1, 1f, false),
    };

    private static readonly (string, string, int, int, float, bool)[] DragonClips =
    {
        ("idle", "Dragon/dragon_baby_idle.png", 0, -1, 5f, true),
        ("walk", "Dragon/dragon_baby_walk.png", 0, -1, 8f, true),
        ("run", "Dragon/dragon_baby_walk.png", 0, -1, 14f, true),
        ("cheer", "Dragon/dragon_baby_cheer.png", 0, -1, 10f, false),
        ("struggle", "Dragon/dragon_baby_struggle.png", 0, -1, 8f, true),
    };

    [MenuItem("Emberway/Setup/Phase 4 Enemies & Dragon")]
    public static void Setup()
    {
        EnsureFolder(AnimFolder);
        EnsureFolder(PrefabFolder);

        SpriteAnimationSet hound = BuildSet("Hound", HoundClips);
        SpriteAnimationSet trapper = BuildSet("Trapper", TrapperClips);
        SpriteAnimationSet gunner = BuildSet("Gunner", GunnerClips);
        SpriteAnimationSet dragon = BuildSet("Dragon", DragonClips);
        SetupCombatFx();
        AssetDatabase.SaveAssets();

        Material spriteMaterial = FindSpriteMaterial();
        BuildEnemyPrefab<HoundEnemy>(HoundPrefab, "Hound", hound, spriteMaterial,
            colliderSize: new Vector2(0.9f, 0.55f), colliderOffset: new Vector2(0f, -0.1f),
            health: 3, posture: 80f, barHeight: 0.8f, telegraphHeight: 0.55f, detection: 6f, moveSpeed: 2.5f);
        BuildEnemyPrefab<TrapperEnemy>(TrapperPrefab, "Trapper", trapper, spriteMaterial,
            colliderSize: new Vector2(0.6f, 0.9f), colliderOffset: new Vector2(0f, -0.05f),
            health: 5, posture: 100f, barHeight: 1.25f, telegraphHeight: 0.9f, detection: 8f, moveSpeed: 1.5f);
        BuildEnemyPrefab<GunnerEnemy>(GunnerPrefab, "Gunner", gunner, spriteMaterial,
            colliderSize: new Vector2(0.6f, 0.9f), colliderOffset: new Vector2(0f, -0.05f),
            health: 4, posture: 100f, barHeight: 1.25f, telegraphHeight: 0.9f, detection: 9f, moveSpeed: 1.5f);
        BuildDragonPrefab(dragon, spriteMaterial);
        AssetDatabase.SaveAssets();

        SetupScene();
        TestCourseBuilder.Build();   // rebuilds the course with the new prefabs and saves the scene
        Debug.Log("[EnemySetupTool] Animation sets, CombatFx, Hound/Trapper/Gunner/BabyDragon prefabs and scene set up. Scene saved.");
    }

    // ---------------- animation sets ----------------

    private static SpriteAnimationSet BuildSet(string name, (string clip, string sheet, int start, int count, float fps, bool loop)[] table)
    {
        string path = $"{AnimFolder}/{name}.asset";
        var set = AssetDatabase.LoadAssetAtPath<SpriteAnimationSet>(path);
        if (set == null)
        {
            set = ScriptableObject.CreateInstance<SpriteAnimationSet>();
            AssetDatabase.CreateAsset(set, path);
        }

        var clips = new List<SpriteAnimationSet.Clip>();
        foreach (var (clip, sheet, start, count, fps, loop) in table)
        {
            Sprite[] all = CombatSetupTool.LoadFrames(Sprites + sheet);
            if (all.Length == 0)
            {
                Debug.LogError($"[EnemySetupTool] No sprites in {Sprites + sheet}. Run Tools/ArtGen/build.py and let Unity import.");
                continue;
            }
            int n = count < 0 ? all.Length - start : Mathf.Min(count, all.Length - start);
            var frames = new Sprite[n];
            System.Array.Copy(all, start, frames, 0, n);
            clips.Add(new SpriteAnimationSet.Clip { Name = clip, Frames = frames, Fps = fps, Loop = loop });
        }
        set.Clips = clips.ToArray();
        EditorUtility.SetDirty(set);
        return set;
    }

    private static void SetupCombatFx()
    {
        var fx = AssetDatabase.LoadAssetAtPath<CombatFx>(CombatFxPath);
        if (fx == null)
        {
            Debug.LogError("[EnemySetupTool] CombatFx asset missing. Run 'Phase 3 Parry & Posture' setup first.");
            return;
        }
        fx.TelegraphParry = CombatSetupTool.LoadFrames(Sprites + "FX/fx_telegraph_parry.png");
        fx.TelegraphDanger = CombatSetupTool.LoadFrames(Sprites + "FX/fx_telegraph_danger.png");
        fx.Poof = CombatSetupTool.LoadFrames(Sprites + "FX/fx_poof.png");
        fx.Sparkle = CombatSetupTool.LoadFrames(Sprites + "FX/fx_sparkle.png");
        fx.Blast = CombatSetupTool.LoadFrames(Sprites + "FX/fx_blast.png");
        fx.Alert = CombatSetupTool.LoadFrames(Sprites + "FX/fx_alert.png");
        fx.Net = CombatSetupTool.LoadFrames(Sprites + "Projectiles/proj_net.png");
        fx.Pellet = CombatSetupTool.LoadFrames(Sprites + "Projectiles/proj_pellet.png");
        fx.NetTrap = CombatSetupTool.LoadFrames(Sprites + "Projectiles/proj_net_trap.png");
        EditorUtility.SetDirty(fx);
    }

    // ---------------- prefabs ----------------

    // Same material as Mira, so every character is lit the same way.
    private static Material FindSpriteMaterial()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        return player != null && player.TryGetComponent(out SpriteRenderer sr) ? sr.sharedMaterial : null;
    }

    private static void BuildEnemyPrefab<T>(string path, string name, SpriteAnimationSet anims, Material material,
        Vector2 colliderSize, Vector2 colliderOffset, int health, float posture, float barHeight,
        float telegraphHeight, float detection, float moveSpeed) where T : Enemy
    {
        var go = new GameObject(name);
        go.tag = "Enemy";
        try
        {
            AddSprite(go, anims, material, EnemyOrder);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 2f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var box = go.AddComponent<BoxCollider2D>();
            box.size = colliderSize;
            box.offset = colliderOffset;

            Set(go.AddComponent<HealthComponent>(), "_maxHealth", health);
            var postureComp = go.AddComponent<PostureComponent>();
            Set(postureComp, "_maxPosture", posture);
            Set(postureComp, "_barHeight", barHeight);

            T enemy = go.AddComponent<T>();
            var so = new SerializedObject(enemy);
            so.FindProperty("_telegraphHeight").floatValue = telegraphHeight;
            so.FindProperty("_detectionRange").floatValue = detection;
            so.FindProperty("_moveSpeed").floatValue = moveSpeed;
            so.FindProperty("_patrolDistance").floatValue = 3f;
            so.FindProperty("_groundLayer").intValue = LayerMask.GetMask("Ground");
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(go, path);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    private static void BuildDragonPrefab(SpriteAnimationSet anims, Material material)
    {
        var go = new GameObject("BabyDragon");
        try
        {
            AddSprite(go, anims, material, DragonOrder);

            // Kinematic: moved by its own code, never pushed. A trigger collider lets Mira's attack
            // (cutting the net) and the trapper's net find it, without blocking anyone.
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.6f, 0.55f);
            box.offset = new Vector2(0f, 0.02f);

            var dragon = go.AddComponent<DragonCompanion>();
            Set(dragon, "_groundLayer", LayerMask.GetMask("Ground"));

            PrefabUtility.SaveAsPrefabAsset(go, DragonPrefab);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    private static void AddSprite(GameObject go, SpriteAnimationSet anims, Material material, int order)
    {
        var sr = go.AddComponent<SpriteRenderer>();
        if (material != null) sr.sharedMaterial = material;
        sr.sortingOrder = order;
        SpriteAnimationSet.Clip idle = anims.Find("idle");
        if (idle != null && idle.Frames.Length > 0) sr.sprite = idle.Frames[0];
        Set(go.AddComponent<SpriteAnimator>(), "_set", anims);
    }

    private static void Set(Object target, string field, int value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Set(Object target, string field, float value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------- scene ----------------

    private static void SetupScene()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogError("[EnemySetupTool] No Player in the open scene.");
            return;
        }
        if (player.TryGetComponent(out SpriteRenderer playerSprite))
        {
            Undo.RecordObject(playerSprite, "Player sorting order");
            playerSprite.sortingOrder = PlayerOrder;
        }

        // The Phase 0-3 placeholder box near the start becomes a Hound (same spot).
        GameObject oldBox = GameObject.Find("PatrolEnemy");
        if (oldBox != null && PrefabUtility.GetPrefabInstanceHandle(oldBox) == null)
        {
            Vector3 pos = oldBox.transform.position;
            Undo.DestroyObjectImmediate(oldBox);
            GameObject hound = InstantiatePrefab(HoundPrefab, null);
            if (hound != null)
            {
                hound.name = "Hound";
                hound.transform.position = new Vector3(pos.x, pos.y - 0.1f, 0f);   // smaller body than the 1x1 box
            }
        }

        // The dragon starts just behind Mira.
        if (Object.FindFirstObjectByType<DragonCompanion>() == null)
        {
            GameObject dragon = InstantiatePrefab(DragonPrefab, null);
            if (dragon != null)
            {
                float feet = player.TryGetComponent(out Collider2D c) ? c.bounds.min.y : player.transform.position.y - 0.45f;
                dragon.transform.position = new Vector3(player.transform.position.x - 1.2f, feet + 0.25f, 0f);
            }
        }
    }

    public static GameObject InstantiatePrefab(string path, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogError($"[EnemySetupTool] Prefab missing: {path}. Run Emberway > Setup > Phase 4 Enemies & Dragon.");
            return null;
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        Undo.RegisterCreatedObjectUndo(go, "Instantiate " + prefab.name);
        return go;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
