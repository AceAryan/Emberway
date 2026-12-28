using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Editor-only: Emberway > Setup > Phase 5 World
//   1. Tile assets from the forest ground sheet, the hearth animation set
//   2. Core scene (copied once from SampleScene, level geometry removed, World object added)
//   3. One scene per room layout in Assets/_Project/World/Rooms/*.txt  (REBUILT every run: edit the .txt)
//   4. Build scene list: Core first, then the rooms
// See Docs/Systems/World.md for the layout format.
public static class WorldBuilder
{
    public const string CoreScenePath = "Assets/_Project/Scenes/Core.unity";
    private const string SampleScenePath = "Assets/_Project/Scenes/SampleScene.unity";
    private const string RoomsFolder = "Assets/_Project/World/Rooms";
    private const string TilesFolder = "Assets/_Project/World/Tiles";
    private const string RoomScenesFolder = "Assets/_Project/Scenes/Rooms";
    private const string ForestArt = "Assets/Art/Sprites/World/Forest/";
    private const string HearthSetPath = "Assets/_Project/ScriptableObjects/Animations/Hearth.asset";
    private const string SpriteLitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
    private const string SpriteUnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
    private const string EnvArt = "Assets/Art/Sprites/World/Environment/";
    private const string PickupArt = "Assets/Art/Sprites/World/Pickups/";
    private const int PickupOrder = 2, GateVeilOrder = 9;

    // Sorting orders (see CLAUDE.md): far trees -20, trees -10, hut -5, bushes/signs -1, ground 0,
    // grass/planks 1, thorns/hearth 2, enemies 3, dragon 4, Mira 5, projectiles 30, effects 40, prompts 45.
    private const int FarTreeOrder = -20, TreeOrder = -10, HutOrder = -5, BackPropOrder = -1, GroundOrder = 0,
                      GrassOrder = 1, PlankOrder = 1, ThornOrder = 2, HearthOrder = 2, PromptOrder = 45, TextOrder = 50;
    // Phase 5.5 graphics: backdrops far behind everything, depth shade over the ground, foreground ferns
    // in front of the characters (but below projectiles / effects).
    private const int SkyOrder = -100, ShadeOrder = 1, RootOrder = 1, RockOrder = 1, MushroomOrder = 1, FernOrder = 8;
    private const int MaxMushroomLights = 8;

    private class Art
    {
        public string Biome = "forest";
        public (string sprite, float factor, float followY)[] Layers;
        public Color GlowLight = new Color(0.45f, 0.95f, 0.85f);   // glowing decor (mushrooms, crystals, vents)
        public readonly Dictionary<string, Art> Biomes = new Dictionary<string, Art>();

        // This art with a biome's own sprites swapped in (anything a biome lacks stays forest art).
        public Art For(string biome) => Biomes.TryGetValue(biome ?? "", out Art b) ? b : this;

        public Tile[] Ground;
        public Sprite[] Plank, Thorns, Bush, Grass, Prompt;
        public Sprite Tree, FarTree, Hut, Sign;
        public SpriteAnimationSet Hearth;
        public Material Material, Unlit;
        public Tile[] Shade;
        public Sprite[] Rock, Fern, Roots, Mushroom, Leaf;
        public Sprite Firefly, Dust, Ember;
        public Sprite[] Bramble, Shard, Shrine, ShrineSpent, Cache;   // Phase 6
        public Dictionary<string, Sprite> Backdrop = new Dictionary<string, Sprite>();

        public Art Clone() => (Art)MemberwiseClone();
    }

    // Phase 7 biomes. Art lives in Assets/Art/Sprites/World/<Folder>/<biome>_*.png (Tools/ArtGen/biomes.py);
    // backdrops are env_bg_<biome>_<layer>.png.
    private static readonly (string id, string folder, Color glow, (string, float, float)[] layers)[] BiomeDefs =
    {
        ("gloom", "Gloom", new Color(0.55f, 0.6f, 1f), new[] { ("gloom_back", 0.92f, 0.95f), ("gloom_crystals", 0.7f, 0.9f), ("gloom_columns", 0.45f, 0.85f) }),
        ("cinder", "Cinder", new Color(1f, 0.5f, 0.2f), new[] { ("cinder_sky", 0.97f, 0.97f), ("cinder_peaks", 0.85f, 0.92f), ("cinder_cliffs", 0.6f, 0.88f) }),
        ("gateway", "Gateway", new Color(0.75f, 0.85f, 1f), new[] { ("gateway_sky", 0.97f, 0.97f), ("gateway_ruins", 0.7f, 0.9f) }),
    };

    private static void LoadBiomes(Art forest)
    {
        foreach (var def in BiomeDefs)
        {
            string dir = $"Assets/Art/Sprites/World/{def.folder}/{def.id}_";
            Art b = forest.Clone();
            b.Biome = def.id;
            b.GlowLight = def.glow;
            b.Layers = def.layers;
            b.Backdrop = new Dictionary<string, Sprite>(forest.Backdrop);
            foreach (var layer in def.layers)
            {
                Sprite bg = First(EnvArt + "env_bg_" + layer.Item1 + ".png");
                if (bg != null) b.Backdrop[layer.Item1] = bg;
            }
            Sprite[] ground = CombatSetupTool.LoadFrames(dir + "ground.png");
            if (ground.Length == 32)
            {
                b.Ground = new Tile[32];
                for (int i = 0; i < 32; i++) b.Ground[i] = TileFor($"{TilesFolder}/{def.id}_ground_{i:00}.asset", ground[i]);
            }
            else Debug.LogWarning($"[WorldBuilder] {def.id}: no ground tiles yet, using forest art.");
            b.Plank = Frames(dir + "plank.png", forest.Plank);
            b.Thorns = Frames(dir + "hazard.png", forest.Thorns);
            b.Bush = Frames(dir + "bush.png", forest.Bush);
            b.Grass = Frames(dir + "grass.png", forest.Grass);
            b.Tree = First(dir + "tree.png") ?? forest.Tree;
            b.FarTree = First(dir + "fartree.png") ?? forest.FarTree;
            b.Rock = Frames(dir + "decor_rock.png", forest.Rock);
            b.Roots = Frames(dir + "decor_hang.png", forest.Roots);
            b.Mushroom = Frames(dir + "decor_glow.png", forest.Mushroom);
            forest.Biomes[def.id] = b;
        }
    }

    private static Sprite[] Frames(string path, Sprite[] fallback)
    {
        Sprite[] f = CombatSetupTool.LoadFrames(path);
        return f.Length > 0 ? f : fallback;
    }

    // =====================================================================
    // Menu
    // =====================================================================

    [MenuItem("Emberway/Setup/Phase 5 World")]
    public static void Setup()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (LoadArt() == null) return;   // creates/updates tiles and the hearth set, checks the art exists
        ProgressionSetupTool.EnsureAssets();
        BossSetupTool.EnsureAssets();
        if (!BuildCore()) return;
        int rooms = BuildAllRooms();
        UpdateBuildSettings();
        EditorSceneManager.OpenScene(CoreScenePath, OpenSceneMode.Single);
        Debug.Log($"[WorldBuilder] Core scene + {rooms} rooms built. Press Play in Core (or in any room scene).");
    }

    [MenuItem("Emberway/World/Rebuild Rooms")]
    public static void RebuildRooms()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (LoadArt() == null) return;
        ProgressionSetupTool.EnsureAssets();
        BossSetupTool.EnsureAssets();
        string open = SceneManager.GetActiveScene().path;
        int rooms = BuildAllRooms();
        UpdateBuildSettings();
        if (!string.IsNullOrEmpty(open) && File.Exists(open)) EditorSceneManager.OpenScene(open, OpenSceneMode.Single);
        Debug.Log($"[WorldBuilder] Rebuilt {rooms} rooms.");
    }

    [MenuItem("Emberway/World/Delete Save")]
    public static void DeleteSave()
    {
        var store = new SaveStore(Application.persistentDataPath);
        for (int i = 0; i < SlotSummary.Slots; i++) store.Delete(i);
        Debug.Log($"[WorldBuilder] All save slots deleted ({Application.persistentDataPath}). Next Play starts a new game.");
    }

    [MenuItem("Emberway/World/Open Save Folder")]
    public static void OpenSaveFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath);

    // =====================================================================
    // Art
    // =====================================================================

    private static Art LoadArt()
    {
        var art = new Art
        {
            Plank = CombatSetupTool.LoadFrames(ForestArt + "forest_plank.png"),
            Thorns = CombatSetupTool.LoadFrames(ForestArt + "forest_thorns.png"),
            Bush = CombatSetupTool.LoadFrames(ForestArt + "forest_bush.png"),
            Grass = CombatSetupTool.LoadFrames(ForestArt + "forest_grass.png"),
            Prompt = CombatSetupTool.LoadFrames(ForestArt + "forest_prompt.png"),
            Tree = First(ForestArt + "forest_tree.png"),
            FarTree = First(ForestArt + "forest_fartree.png"),
            Hut = First(ForestArt + "forest_hut.png"),
            Sign = First(ForestArt + "forest_sign.png"),
            Material = AssetDatabase.LoadAssetAtPath<Material>(SpriteLitMaterial),
            Unlit = AssetDatabase.LoadAssetAtPath<Material>(SpriteUnlitMaterial),
            Rock = CombatSetupTool.LoadFrames(EnvArt + "env_decor_rock.png"),
            Fern = CombatSetupTool.LoadFrames(EnvArt + "env_decor_fern.png"),
            Roots = CombatSetupTool.LoadFrames(EnvArt + "env_decor_roots.png"),
            Mushroom = CombatSetupTool.LoadFrames(EnvArt + "env_decor_mushroom.png"),
            Leaf = CombatSetupTool.LoadFrames(EnvArt + "env_particle_leaf.png"),
            Firefly = First(EnvArt + "env_particle_firefly.png"),
            Dust = First(EnvArt + "env_particle_dust.png"),
            Ember = First(EnvArt + "env_particle_ember.png"),
            Bramble = CombatSetupTool.LoadFrames(PickupArt + "pickup_bramble.png"),
            Shard = CombatSetupTool.LoadFrames(PickupArt + "pickup_shard.png"),
            Shrine = CombatSetupTool.LoadFrames(PickupArt + "pickup_shrine.png"),
            ShrineSpent = CombatSetupTool.LoadFrames(PickupArt + "pickup_shrine_spent.png"),
            Cache = CombatSetupTool.LoadFrames(PickupArt + "pickup_cache.png"),
        };
        foreach (string layer in new[] { "forest_sky", "forest_hills", "forest_pines", "forest_trees", "cave_back", "cave_pillars" })
            art.Backdrop[layer] = First(EnvArt + "env_bg_" + layer + ".png");
        Sprite[] ground = CombatSetupTool.LoadFrames(ForestArt + "forest_ground.png");
        Sprite[] shade = CombatSetupTool.LoadFrames(EnvArt + "env_decor_shade.png");
        if (ground.Length != 32 || art.Plank.Length != 3 || art.Tree == null || shade.Length != 3 || art.Firefly == null || art.Bramble.Length != 3)
        {
            Debug.LogError("[WorldBuilder] Forest / environment sprites missing. Run python Tools/ArtGen/build.py and let Unity import them.");
            return null;
        }
        EnsureFolder(TilesFolder);
        art.Ground = new Tile[ground.Length];
        for (int i = 0; i < ground.Length; i++)
            art.Ground[i] = TileFor($"{TilesFolder}/forest_ground_{i:00}.asset", ground[i]);
        art.Shade = new Tile[shade.Length];
        for (int i = 0; i < shade.Length; i++)
            art.Shade[i] = TileFor($"{TilesFolder}/depth_shade_{i}.asset", shade[i], Tile.ColliderType.None);
        art.Hearth = BuildHearthSet();
        LoadBiomes(art);
        AssetDatabase.SaveAssets();
        return art;
    }

    private static Sprite First(string path)
    {
        Sprite[] s = CombatSetupTool.LoadFrames(path);
        return s.Length > 0 ? s[0] : null;
    }

    private static Tile TileFor(string path, Sprite sprite, Tile.ColliderType collider = Tile.ColliderType.Grid)
    {
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, path);
        }
        tile.sprite = sprite;
        tile.colliderType = collider;   // Grid = full square collider whatever the sprite's shape
        EditorUtility.SetDirty(tile);
        return tile;
    }

    private static SpriteAnimationSet BuildHearthSet()
    {
        var set = AssetDatabase.LoadAssetAtPath<SpriteAnimationSet>(HearthSetPath);
        if (set == null)
        {
            EnsureFolder(Path.GetDirectoryName(HearthSetPath).Replace('\\', '/'));
            set = ScriptableObject.CreateInstance<SpriteAnimationSet>();
            AssetDatabase.CreateAsset(set, HearthSetPath);
        }
        set.Clips = new[]
        {
            new SpriteAnimationSet.Clip { Name = "unlit", Frames = CombatSetupTool.LoadFrames(ForestArt + "forest_hearth_unlit.png"), Fps = 1f, Loop = true },
            new SpriteAnimationSet.Clip { Name = "lit", Frames = CombatSetupTool.LoadFrames(ForestArt + "forest_hearth_lit.png"), Fps = 10f, Loop = true },
        };
        EditorUtility.SetDirty(set);
        return set;
    }

    // =====================================================================
    // Core scene
    // =====================================================================

    private static bool BuildCore()
    {
        if (!File.Exists(CoreScenePath))
        {
            if (!AssetDatabase.CopyAsset(SampleScenePath, CoreScenePath))
            {
                Debug.LogError($"[WorldBuilder] Couldn't copy {SampleScenePath} to {CoreScenePath}.");
                return false;
            }
        }
        Scene scene = EditorSceneManager.OpenScene(CoreScenePath, OpenSceneMode.Single);

        // Core holds only what persists: no level geometry, no enemies (rooms bring those).
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == "Ground" || root.name == "TestCourse" || root.name == "CameraBounds" || root.GetComponent<Enemy>() != null)
                Object.DestroyImmediate(root);

        GameObject world = GameObject.Find("World") ?? new GameObject("World");
        GetOrAdd<WorldManager>(world);
        GetOrAdd<GameSession>(world);
        var director = GetOrAdd<CompanionDirector>(world);
        var dragon = Object.FindFirstObjectByType<DragonCompanion>(FindObjectsInactive.Include);
        SetField(director, "_dragon", dragon);

        CinemachineCamera vcam = Object.FindFirstObjectByType<CinemachineCamera>();
        if (vcam != null) GetOrAdd<CinemachineConfiner2D>(vcam.gameObject).BoundingShape2D = null;   // each room sets its own
        Camera cam = Camera.main;
        if (cam != null) cam.clearFlags = CameraClearFlags.SolidColor;

        if (dragon == null) Debug.LogWarning("[WorldBuilder] No BabyDragon in Core. Run Phase 4 setup on SampleScene first, then delete Core.unity and rerun.");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return true;
    }

    // =====================================================================
    // Rooms
    // =====================================================================

    private static int BuildAllRooms()
    {
        EnsureFolder(RoomScenesFolder);
        int built = 0;
        var names = new HashSet<string>();
        var layouts = new List<RoomLayout>();
        foreach (string file in Directory.GetFiles(RoomsFolder, "*.txt"))
        {
            RoomLayout layout = RoomLayout.Parse(File.ReadAllText(file));
            string fileName = Path.GetFileNameWithoutExtension(file);
            if (layout.IsValid && layout.Name != fileName)
                layout.Errors.Add($"name '{layout.Name}' must match the file name '{fileName}'");
            if (!layout.IsValid)
            {
                Debug.LogError($"[WorldBuilder] {file}:\n  " + string.Join("\n  ", layout.Errors));
                continue;
            }
            layouts.Add(layout);
            names.Add(layout.Name);
        }

        foreach (RoomLayout layout in layouts)
        {
            ValidateDoors(layout, layouts);
            if (BuildRoom(layout)) built++;
        }
        BakeWorldMap(layouts);
        return built;
    }

    public const string WorldMapPath = "Assets/_Project/Resources/WorldMap.asset";

    // Phase 8: room positions for the world map (WorldAtlas, from the doors) -> Resources/WorldMap.asset.
    private static void BakeWorldMap(List<RoomLayout> layouts)
    {
        var byName = new Dictionary<string, RoomLayout>();
        foreach (RoomLayout l in layouts) byName[l.Name] = l;
        var problems = new List<string>();
        string start = byName.ContainsKey("Hut") ? "Hut" : layouts.Count > 0 ? layouts[0].Name : "";
        Dictionary<string, WorldAtlas.Cell> cells = WorldAtlas.Layout(byName, start, problems);
        foreach (string p in problems) Debug.LogWarning("[WorldBuilder] World map: " + p);

        var map = AssetDatabase.LoadAssetAtPath<WorldMapData>(WorldMapPath);
        if (map == null)
        {
            map = ScriptableObject.CreateInstance<WorldMapData>();
            AssetDatabase.CreateAsset(map, WorldMapPath);
        }
        map.Rooms.Clear();
        foreach (var kv in cells)
        {
            RoomLayout l = byName[kv.Key];
            var entry = new WorldMapData.RoomEntry
            {
                Room = l.Name, Rect = new RectInt(kv.Value.X, kv.Value.Y, kv.Value.Width, kv.Value.Height),
                Biome = l.Biome, Boss = l.Boss,
            };
            for (int y = 0; y < l.Height && entry.HearthId.Length == 0; y++)
                for (int x = 0; x < l.Width; x++)
                    if (l.At(x, y) == '*') { entry.HearthId = l.Name.ToLowerInvariant() + "_hearth"; entry.HearthCell = new Vector2Int(x, y); break; }
            map.Rooms.Add(entry);
        }
        map.Rooms.Sort((a, b) => a.Rect.x.CompareTo(b.Rect.x));
        EditorUtility.SetDirty(map);
        AssetDatabase.SaveAssets();
    }

    // Every door's target room must exist and lead back through the matching door.
    private static void ValidateDoors(RoomLayout layout, List<RoomLayout> all)
    {
        foreach (RoomLayout.Door d in layout.Doors)
        {
            RoomLayout target = all.Find(l => l.Name == d.TargetRoom);
            if (target == null)
            {
                Debug.LogError($"[WorldBuilder] {layout.Name} door {d.Letter} -> unknown room '{d.TargetRoom}'.");
                continue;
            }
            RoomLayout.Door back = target.FindDoor(d.TargetDoor);
            if (back == null)
                Debug.LogError($"[WorldBuilder] {layout.Name} door {d.Letter} -> {d.TargetRoom} has no door {d.TargetDoor}.");
            else if (back.TargetRoom != layout.Name || back.TargetDoor != d.Letter)
                Debug.LogWarning($"[WorldBuilder] {layout.Name} door {d.Letter} -> {d.TargetRoom} {d.TargetDoor}, but that door leads to {back.TargetRoom} {back.TargetDoor} (one-way?).");
        }
    }

    private static bool BuildRoom(RoomLayout layout)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // Load the art AFTER creating the scene: opening/creating a scene unloads assets nothing
        // references yet, which turns earlier-loaded tiles and sprites into dead (null) references.
        Art art = LoadArt();
        if (art == null) return false;
        art = art.For(layout.Biome);
        var root = new GameObject("Room");
        Room room = root.AddComponent<Room>();
        int groundLayer = LayerMask.NameToLayer("Ground");

        // camera bounds = the whole room
        var boundsGo = Child(root, "CameraBounds", Vector3.zero);
        boundsGo.layer = 2;   // Ignore Raycast
        var poly = boundsGo.AddComponent<PolygonCollider2D>();
        poly.isTrigger = true;
        poly.points = new[] { new Vector2(0, 0), new Vector2(layout.Width, 0), new Vector2(layout.Width, layout.Height), new Vector2(0, layout.Height) };

        // ground tilemap (one composite collider for the whole room)
        var grid = Child(root, "Grid", Vector3.zero);
        grid.AddComponent<Grid>();
        var groundGo = Child(grid, "Ground", Vector3.zero);
        groundGo.layer = groundLayer;
        var tilemap = groundGo.AddComponent<Tilemap>();
        var tr = groundGo.AddComponent<TilemapRenderer>();
        tr.sortingOrder = GroundOrder;
        if (art.Material != null) tr.sharedMaterial = art.Material;
        var body = groundGo.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;
        var tc = groundGo.AddComponent<TilemapCollider2D>();
        tc.compositeOperation = Collider2D.CompositeOperation.Merge;
        var composite = groundGo.AddComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;

        GameObject props = Child(root, "Props", Vector3.zero);
        GameObject platforms = Child(root, "Platforms", Vector3.zero);
        GameObject hazards = Child(root, "Hazards", Vector3.zero);
        GameObject enemies = Child(root, "Enemies", Vector3.zero);
        GameObject doors = Child(root, "Doors", Vector3.zero);
        Transform spawn = null;
        int hearths = 0;
        var brambleDone = new HashSet<Vector2Int>();

        for (int y = 0; y < layout.Height; y++)
        {
            for (int x = 0; x < layout.Width; x++)
            {
                char c = layout.At(x, y);
                switch (c)
                {
                    case '#':
                        int mask = layout.GroundMask(x, y);
                        tilemap.SetTile(new Vector3Int(x, y, 0), art.Ground[mask * 2 + (Hash(x, y) & 1)]);
                        if ((mask & 1) != 0 && layout.At(x, y + 1) == '.' && Hash(x, y, 3) % 100 < 35)
                            Sprite(props, "Grass", art.Grass[Hash(x, y, 5) % art.Grass.Length],
                                   new Vector3(x + 0.3f + (Hash(x, y, 7) % 40) / 100f, y + 1.25f, 0f), GrassOrder, art);
                        break;
                    case '-':
                        if (layout.At(x - 1, y) != '-') BuildPlank(platforms, layout, x, y, groundLayer, art);
                        break;
                    case '^':
                        if (layout.At(x - 1, y) != '^') BuildThorns(hazards, layout, x, y, art);
                        break;
                    case '@':
                        spawn = Child(root, "Spawn", new Vector3(x + 0.5f, y + 0.6f, 0f)).transform;
                        break;
                    case '*':
                        BuildHearth(props, layout, x, y, hearths++, art);
                        break;
                    case '&':
                        Child(props, "DragonCaptiveSpot", new Vector3(x + 0.5f, y + 0.3f, 0f)).AddComponent<DragonCaptiveSpot>();
                        break;
                    case 'u':
                        var hut = Sprite(props, "Hut", art.Hut, new Vector3(x + 0.5f, y + 2f, 0f), HutOrder, art);
                        // the round window (forest.py hut: pixel 56,84 of 160x128) glows warm
                        PointLight(hut, "Window Glow", new Vector3(x + 0.5f - 0.75f, y + 2f - 0.625f, 0f),
                                   new Color(1f, 0.82f, 0.48f), 0.9f, 3.2f, 0.12f);
                        break;
                    case '|': Sprite(props, "Tree", art.Tree, new Vector3(x + 0.5f, y + 3f, 0f), TreeOrder, art); break;
                    case '!': Sprite(props, "FarTree", art.FarTree, new Vector3(x + 0.5f, y + 3f, 0f), FarTreeOrder, art); break;
                    case 'b': Sprite(props, "Bush", art.Bush[Hash(x, y) % art.Bush.Length], new Vector3(x + 0.5f, y + 0.5f, 0f), BackPropOrder, art); break;
                    case 'h': PlaceEnemy(enemies, EnemySetupTool.HoundPrefab, "Hound", x, y); break;
                    case 't': PlaceEnemy(enemies, EnemySetupTool.TrapperPrefab, "Trapper", x, y); break;
                    case 'g': PlaceEnemy(enemies, EnemySetupTool.GunnerPrefab, "Gunner", x, y); break;
                    case 's': PlaceEnemy(enemies, BossSetupTool.ShellbackPrefab, "Shellback", x, y); break;
                    case 'v': PlaceEnemy(enemies, BossSetupTool.CaveBatPrefab, "CaveBat", x, y, hang: true); break;
                    case 'c': PlaceEnemy(enemies, BossSetupTool.SpitterPrefab, "CinderSpitter", x, y); break;
                    case 'x': break;   // boss fighters: BuildBossArena
                    case '%':
                        if (!brambleDone.Contains(new Vector2Int(x, y))) BuildBramble(props, layout, x, y, groundLayer, art, brambleDone);
                        break;
                    case '+': BuildShard(props, layout, x, y, art); break;
                    case '$': BuildShrine(props, layout, x, y, art); break;
                    case 'o': BuildCache(props, layout, x, y, art); break;
                    case '=': BuildRealmGate(props, x, y, art); break;
                    case 'm': BuildMemento(props, x, y, art); break;
                    default:
                        if (char.IsDigit(c) && layout.Signs.TryGetValue(c, out string text))
                            BuildSign(props, text, x, y, art);
                        else if (char.IsDigit(c) && layout.Notices.TryGetValue(c, out string notice))
                            BuildNoticeZone(props, c, notice, x, y);
                        else if (char.IsDigit(c) && layout.Talks.TryGetValue(c, out string talk))
                            BuildTalkZone(props, c, talk, x, y);
                        break;
                }
            }
        }

        RoomDoor firstDoor = null;
        foreach (RoomLayout.Door d in layout.Doors)
        {
            RoomDoor door = BuildDoor(doors, layout, d);
            if (!string.IsNullOrEmpty(d.Requires)) BuildDoorGate(door, layout, d, groundLayer, art);
            if (firstDoor == null) firstDoor = door;
        }
        if (spawn == null)   // no '@': start at the first door's arrival point
        {
            Vector3 p = firstDoor != null ? (Vector3)firstDoor.SpawnPoint : new Vector3(layout.Width * 0.5f, layout.Height * 0.5f, 0f);
            spawn = Child(root, "Spawn", p).transform;
        }

        if (layout.Boss.Length > 0) BuildBossArena(root, enemies, layout);
        PlaceRemix(enemies, layout);
        BuildDepthShade(grid, layout, art);
        BuildDecor(props, layout, art);
        BuildBackdrop(root, layout, art);
        BuildAtmosphere(root, layout, art);
        GlobalLightForEditing(root, layout);

        tilemap.CompressBounds();
        if (tilemap.GetUsedTilesCount() == 0 && layout.Height > 0)
            Debug.LogError($"[WorldBuilder] {layout.Name}: ground tilemap is empty (tiles failed to load).");

        // The tilemap collider normally builds its shapes on a LATER editor update, so the composite
        // would be saved with no geometry (= no floor). Build both now, before saving.
        tc.ProcessTilemapChanges();
        composite.GenerateGeometry();
        if (composite.pathCount == 0 && tilemap.GetUsedTilesCount() > 0)
            Debug.LogError($"[WorldBuilder] {layout.Name}: ground collider has no shape.");

        Color bg = new Color(0.106f, 0.169f, 0.157f);
        if (RoomLayout.TryParseHex(layout.Background, out float r, out float g, out float b)) bg = new Color(r, g, b);
        room.Configure(layout.Name, poly, spawn, bg);
        room.SetAmbience(layout.Ambience);
        room.SetMusic("mus_" + layout.Biome);
        room.SetDark(layout.Dark);
        AmbientLight(layout, out Color lightColor, out float lightIntensity);
        room.SetLighting(lightColor, lightIntensity);

        EditorSceneManager.SaveScene(scene, $"{RoomScenesFolder}/{layout.Name}.unity");
        return true;
    }

    private static void BuildPlank(GameObject parent, RoomLayout layout, int x0, int y, int groundLayer, Art art)
    {
        int x1 = x0;
        while (layout.At(x1 + 1, y) == '-') x1++;
        int n = x1 - x0 + 1;
        var plank = Child(parent, "Plank", new Vector3(x0, y + 1f, 0f));   // origin = top-left of the run
        plank.layer = groundLayer;
        var box = plank.AddComponent<BoxCollider2D>();
        const float thickness = 10f / 32f;   // the plank's visible wood
        box.size = new Vector2(n, thickness);
        box.offset = new Vector2(n * 0.5f, -thickness * 0.5f);
        for (int i = 0; i < n; i++)
        {
            Sprite s = n == 1 ? art.Plank[1] : i == 0 ? art.Plank[0] : i == n - 1 ? art.Plank[2] : art.Plank[1];
            Sprite(plank, "Board", s, new Vector3(x0 + i + 0.5f, y + 0.75f, 0f), PlankOrder, art);
        }
    }

    private static void BuildThorns(GameObject parent, RoomLayout layout, int x0, int y, Art art)
    {
        int x1 = x0;
        while (layout.At(x1 + 1, y) == '^') x1++;
        int n = x1 - x0 + 1;
        var thorns = Child(parent, "Thorns", new Vector3(x0, y, 0f));
        var box = thorns.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(n - 0.3f, 0.4f);              // a little forgiving at the edges
        box.offset = new Vector2(n * 0.5f, 0.2f);
        thorns.AddComponent<HazardZone>();
        for (int i = 0; i < n; i++)
            Sprite(thorns, "Bramble", art.Thorns[Hash(x0 + i, y) % art.Thorns.Length], new Vector3(x0 + i + 0.5f, y + 0.25f, 0f), ThornOrder, art);
    }

    private static void BuildHearth(GameObject parent, RoomLayout layout, int x, int y, int index, Art art)
    {
        var go = Child(parent, "Hearth", new Vector3(x + 0.5f, y + 0.5f, 0f));
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = HearthOrder;
        if (art.Material != null) sr.sharedMaterial = art.Material;
        sr.sprite = art.Hearth.Clips[0].Frames.Length > 0 ? art.Hearth.Clips[0].Frames[0] : null;
        var anim = go.AddComponent<SpriteAnimator>();
        SetField(anim, "_set", art.Hearth);
        SetString(anim, "_defaultClip", "unlit");

        var prompt = Sprite(go, "Prompt", art.Prompt.Length > 0 ? art.Prompt[0] : null, new Vector3(x + 0.5f, y + 1.7f, 0f), PromptOrder, art);
        string id = layout.Name.ToLowerInvariant() + "_hearth" + (index > 0 ? (index + 1).ToString() : "");
        // Rest spot: on the side with more floor (left by default).
        float side = layout.IsSolid(x - 1, y - 1) ? -1f : 1f;
        var hearth = go.AddComponent<Hearth>();
        hearth.Configure(id, prompt.GetComponent<SpriteRenderer>(), art.Prompt, new Vector2(side * 1f, 0.1f));
        Light2D glow = PointLight(go, "Glow", new Vector3(x + 0.5f, y + 0.8f, 0f), new Color(1f, 0.6f, 0.24f), 1.15f, 5.5f, 0.22f);
        var embers = Child(go, "Embers", new Vector3(x + 0.5f, y + 0.75f, 0f)).AddComponent<ParticleSystem>();
        AtmosphereFx.Embers(embers, art.Ember, art.Unlit);
        hearth.SetEffects(glow, embers);
    }

    private static void BuildSign(GameObject parent, string text, int x, int y, Art art)
    {
        var post = Sprite(parent, "Sign", art.Sign, new Vector3(x + 0.5f, y + 0.5f, 0f), BackPropOrder, art);
        var label = Child(post, "Text", new Vector3(x + 0.5f, y + 2.3f, 0f));
        var tm = label.AddComponent<TextMesh>();
        tm.text = text;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontSize = 48;
        tm.characterSize = 0.05f;
        tm.color = new Color(1f, 0.96f, 0.76f);   // palette SPARK
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var mr = label.GetComponent<MeshRenderer>();
        mr.sharedMaterial = tm.font.material;
        mr.sortingOrder = TextOrder;
        label.AddComponent<ProximityText>();
    }

    // Invisible 3x6 trigger standing on the cell: walking through it shows the notice on screen.
    private static void BuildNoticeZone(GameObject parent, char id, string text, int x, int y)
    {
        var go = Child(parent, $"Notice {id}", new Vector3(x + 0.5f, y + 3f, 0f));
        go.layer = 2;   // Ignore Raycast
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(3f, 6f);
        NoticeStyle style = NoticeZone.ParseStyle(ref text);
        go.AddComponent<NoticeZone>().Configure(id.ToString(), text, style);
    }

    // Phase 9: invisible 3x6 trigger that plays a conversation once per save.
    private static void BuildTalkZone(GameObject parent, char id, string dialogue, int x, int y)
    {
        var go = Child(parent, $"Talk {id} ({dialogue})", new Vector3(x + 0.5f, y + 3f, 0f));
        go.layer = 2;   // Ignore Raycast
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(3f, 6f);
        go.AddComponent<DialogueZone>().Configure(dialogue);
    }

    // Phase 9: the realm gate, standing on its cell; walking up to it starts the finale.
    private static void BuildRealmGate(GameObject parent, int x, int y, Art art)
    {
        Sprite[] frames = CombatSetupTool.LoadFrames(GateSprite);
        GameObject gate = Sprite(parent, "Realm Gate", frames.Length > 0 ? frames[0] : null, new Vector3(x + 0.5f, y + 2f, 0f), HutOrder, art);
        gate.AddComponent<RealmGate>().Configure(frames);
        var box = gate.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(3f, 4f);
        gate.layer = 2;
        PointLight(gate, "Gate Light", new Vector3(x + 0.5f, y + 1.6f, 0f), new Color(0.55f, 1f, 0.85f), 1.4f, 6f, 0.05f);
    }

    private const string GateSprite = "Assets/Art/Sprites/World/Gateway/gate_realm.png";
    private const string MementoSprite = "Assets/Art/Sprites/World/Pickups/memento_scale.png";

    // Phase 10: the glowing scale on its stand (only visible after the ending); breaking it starts New Game+.
    private static void BuildMemento(GameObject parent, int x, int y, Art art)
    {
        Sprite[] frames = CombatSetupTool.LoadFrames(MementoSprite);
        GameObject m = Sprite(parent, "Memento", frames.Length > 0 ? frames[0] : null, new Vector3(x + 0.5f, y + 0.5f, 0f), HutOrder + 4, art);
        var prompt = Sprite(m, "Prompt", art.Prompt.Length > 0 ? art.Prompt[0] : null, new Vector3(x + 0.5f, y + 1.7f, 0f), PromptOrder, art);
        m.AddComponent<Memento>().Configure(frames, prompt.GetComponent<SpriteRenderer>(), art.Prompt);
        PointLight(m, "Scale Glow", new Vector3(x + 0.5f, y + 0.9f, 0f), new Color(1f, 0.55f, 0.3f), 1f, 2.5f, 0.15f);
    }

    // Phase 10: enemies that only exist in New Game+ (layout '?' + remix:).
    private static void PlaceRemix(GameObject parent, RoomLayout layout)
    {
        foreach (var (x, y, kind) in layout.RemixCells())
        {
            GameObject e = kind switch
            {
                't' => PlaceEnemy(parent, EnemySetupTool.TrapperPrefab, "Trapper (NG+)", x, y),
                'g' => PlaceEnemy(parent, EnemySetupTool.GunnerPrefab, "Gunner (NG+)", x, y),
                's' => PlaceEnemy(parent, BossSetupTool.ShellbackPrefab, "Shellback (NG+)", x, y),
                'v' => PlaceEnemy(parent, BossSetupTool.CaveBatPrefab, "CaveBat (NG+)", x, y, hang: true),
                'c' => PlaceEnemy(parent, BossSetupTool.SpitterPrefab, "CinderSpitter (NG+)", x, y),
                _ => PlaceEnemy(parent, EnemySetupTool.HoundPrefab, "Hound (NG+)", x, y),
            };
            if (e != null) e.AddComponent<NewGamePlusOnly>();
        }
    }

    private static RoomDoor BuildDoor(GameObject parent, RoomLayout layout, RoomLayout.Door d)
    {
        float w = d.MaxX - d.MinX + 1, h = d.MaxY - d.MinY + 1;
        var go = Child(parent, $"Door {d.Letter} -> {d.TargetRoom} {d.TargetDoor}",
                       new Vector3(d.MinX + w * 0.5f, d.MinY + h * 0.5f, 0f));
        go.layer = 2;   // Ignore Raycast: never blocks ground checks
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(w, h);

        Vector3 arrive;
        switch (d.Edge)
        {
            case RoomLayout.Edge.Left: arrive = new Vector3(d.MinX + 2.5f, d.MinY + 0.6f, 0f); break;
            case RoomLayout.Edge.Right: arrive = new Vector3(d.MaxX - 1.5f, d.MinY + 0.6f, 0f); break;
            case RoomLayout.Edge.Top: arrive = new Vector3(d.MinX + w * 0.5f, d.MinY - 1f, 0f); break;
            default: arrive = BesideHole(layout, d); break;   // came UP through a floor opening
        }
        Transform spawn = Child(go, "Arrival", arrive).transform;
        var door = go.AddComponent<RoomDoor>();
        door.Configure(d.Letter.ToString(), d.TargetRoom, d.TargetDoor.ToString(), d.Edge, spawn);
        return door;
    }

    // Floor next to a hole in the ground (left side if possible), standing height.
    private static Vector3 BesideHole(RoomLayout layout, RoomLayout.Door d)
    {
        foreach (int cx in new[] { d.MinX - 2, d.MaxX + 2, d.MinX - 1, d.MaxX + 1 })
            for (int y = 1; y < layout.Height; y++)
                if (!layout.IsSolid(cx, y) && layout.IsSolid(cx, y - 1))
                    return new Vector3(cx + 0.5f, y + 0.6f, 0f);
        return new Vector3(d.MinX + (d.MaxX - d.MinX + 1) * 0.5f, 3f, 0f);
    }

    // =====================================================================
    // Phase 6: progression pickups and gates
    // =====================================================================

    // A connected patch of '%' cells = one bramble gate (burns as a whole). Each cell is solid.
    private static void BuildBramble(GameObject parent, RoomLayout layout, int x0, int y0, int groundLayer, Art art, HashSet<Vector2Int> done)
    {
        var cells = new List<Vector2Int>();
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(new Vector2Int(x0, y0));
        done.Add(new Vector2Int(x0, y0));
        while (queue.Count > 0)
        {
            Vector2Int c = queue.Dequeue();
            cells.Add(c);
            foreach (Vector2Int n in new[] { c + Vector2Int.up, c + Vector2Int.down, c + Vector2Int.left, c + Vector2Int.right })
                if (layout.At(n.x, n.y) == '%' && done.Add(n)) queue.Enqueue(n);
        }
        int minX = int.MaxValue, minY = int.MaxValue;
        foreach (Vector2Int c in cells) { minX = Mathf.Min(minX, c.x); minY = Mathf.Min(minY, c.y); }
        var gate = Child(parent, "Bramble Gate", new Vector3(minX + 0.5f, minY + 0.5f, 0f));
        gate.layer = groundLayer;
        var renderers = new List<SpriteRenderer>();
        foreach (Vector2Int c in cells)
        {
            var cell = Sprite(gate, "Bramble", art.Bramble[Hash(c.x, c.y, 31) % art.Bramble.Length], new Vector3(c.x + 0.5f, c.y + 0.5f, 0f), ThornOrder, art);
            cell.layer = groundLayer;
            var box = cell.AddComponent<BoxCollider2D>();
            box.size = Vector2.one;
            renderers.Add(cell.GetComponent<SpriteRenderer>());
        }
        gate.AddComponent<BrambleGate>().Configure($"{layout.Name}/{minX}_{minY}", renderers.ToArray());
    }

    private static void BuildShard(GameObject parent, RoomLayout layout, int x, int y, Art art)
    {
        var go = Sprite(parent, "Heart Shard", art.Shard.Length > 0 ? art.Shard[0] : null, new Vector3(x + 0.5f, y + 0.5f, 0f), PickupOrder, art);
        go.AddComponent<HeartShardPickup>().Configure($"{layout.Name}/{x}_{y}");
    }

    private static void BuildShrine(GameObject parent, RoomLayout layout, int x, int y, Art art)
    {
        // 32x48 sprite, pivot centre: its base sits on the cell's bottom edge
        var go = Sprite(parent, "Ember Shrine", art.Shrine.Length > 0 ? art.Shrine[0] : null, new Vector3(x + 0.5f, y + 0.75f, 0f), HearthOrder, art);
        go.AddComponent<EmberShrine>().Configure(layout.Shrine);
    }

    private static void BuildCache(GameObject parent, RoomLayout layout, int x, int y, Art art)
    {
        var go = Sprite(parent, "Spark Jar", art.Cache.Length > 0 ? art.Cache[0] : null, new Vector3(x + 0.5f, y + 0.25f, 0f), PickupOrder, art);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.6f, 0.6f);
        go.AddComponent<SparkCache>().Configure($"{layout.Name}/{x}_{y}", 25);
    }

    // A wall one tile inside a gated door, a trigger in front of it for the "why" message, and for
    // darkness gates a black veil.
    private static void BuildDoorGate(RoomDoor door, RoomLayout layout, RoomLayout.Door d, int groundLayer, Art art)
    {
        float w = d.MaxX - d.MinX + 1, h = d.MaxY - d.MinY + 1;
        Vector2 inward = d.Edge == RoomLayout.Edge.Left ? Vector2.right : d.Edge == RoomLayout.Edge.Right ? Vector2.left
                       : d.Edge == RoomLayout.Edge.Bottom ? Vector2.up : Vector2.down;
        bool side = d.Edge == RoomLayout.Edge.Left || d.Edge == RoomLayout.Edge.Right;
        Vector3 centre = new Vector3(d.MinX + w * 0.5f, d.MinY + h * 0.5f, 0f) + (Vector3)inward;
        var go = Child(door.gameObject, "Gate (" + d.Requires + ")", centre);
        var wallGo = Child(go, "Wall", centre);
        wallGo.layer = groundLayer;
        var wall = wallGo.AddComponent<BoxCollider2D>();
        wall.size = side ? new Vector2(0.5f, h + 2f) : new Vector2(w, 0.5f);
        var sense = go.AddComponent<BoxCollider2D>();
        sense.isTrigger = true;
        sense.size = side ? new Vector2(3f, h + 2f) : new Vector2(w + 2f, 3f);
        go.layer = 2;   // Ignore Raycast

        SpriteRenderer veil = null;
        if (d.Requires == AbilityIds.CandleLight && art.Shade.Length > 0)
        {
            var v = Sprite(go, "Darkness", art.Shade[art.Shade.Length - 1].sprite, centre + (Vector3)inward * 0.5f, GateVeilOrder, art);
            v.transform.localScale = side ? new Vector3(3f, h + 3f, 1f) : new Vector3(w + 3f, 3f, 1f);
            veil = v.GetComponent<SpriteRenderer>();
            veil.color = Color.black;
            veil.sharedMaterial = art.Unlit;
        }
        go.AddComponent<DoorGate>().Configure(door, wall, veil);
        door.SetRequirement(d.Requires);
    }

    // Stands the enemy on the floor of its cell (bats: hang from the ceiling of the cell above).
    private static GameObject PlaceEnemy(GameObject parent, string prefab, string name, int x, int y, bool hang = false)
    {
        GameObject e = EnemySetupTool.InstantiatePrefab(prefab, parent.transform);
        if (e == null) return null;
        e.name = name;
        BoxCollider2D box = e.GetComponent<BoxCollider2D>();
        if (hang)
        {
            float top = box != null ? box.offset.y + box.size.y * 0.5f : 0.5f;
            e.transform.position = new Vector3(x + 0.5f, y + 1f - top - 0.02f, 0f);
        }
        else
        {
            float bottom = box != null ? box.offset.y - box.size.y * 0.5f : -0.5f;
            e.transform.position = new Vector3(x + 0.5f, y - bottom + 0.02f, 0f);
        }
        return e;
    }

    // Phase 7: the room's boss fighters stand on its 'x' cells (in order); a BossArena runs the fight.
    private static void BuildBossArena(GameObject root, GameObject enemies, RoomLayout layout)
    {
        string[] prefabs;
        float health = 1f, posture = 1f;
        switch (layout.Boss)
        {
            case BossCatalog.Hunters:
                prefabs = new[] { EnemySetupTool.TrapperPrefab, EnemySetupTool.GunnerPrefab, EnemySetupTool.HoundPrefab };
                health = 3f; posture = 1.5f;
                break;
            case BossCatalog.Gloom: prefabs = new[] { BossSetupTool.GloomwingPrefab }; break;
            case BossCatalog.Cinder: prefabs = new[] { BossSetupTool.WardenPrefab }; break;
            default: Debug.LogError($"[WorldBuilder] {layout.Name}: no fighters for boss '{layout.Boss}'."); return;
        }
        var fighters = new List<Enemy>();
        var cells = layout.BossCells();
        for (int i = 0; i < cells.Count && i < prefabs.Length; i++)
        {
            GameObject e = PlaceEnemy(enemies, prefabs[i], "Boss " + Path.GetFileNameWithoutExtension(prefabs[i]), cells[i].x, cells[i].y);
            if (e != null) fighters.Add(e.GetComponent<Enemy>());
        }
        var arena = Child(root, "BossArena", Vector3.zero).AddComponent<BossArena>();
        arena.Configure(layout.Boss, new Rect(1f, 1f, layout.Width - 2f, layout.Height - 2f), fighters, health, posture);
    }

    // =====================================================================
    // Atmosphere (Phase 5.5): depth shade, decor, backdrops, particles, lights
    // =====================================================================

    // Ground gets darker the deeper it is from any open air (4-neighbour distance): reads as volume
    // instead of a flat brown wall. Surface tiles (distance 1) stay as drawn.
    private static void BuildDepthShade(GameObject grid, RoomLayout layout, Art art)
    {
        var go = Child(grid, "DepthShade", Vector3.zero);
        var map = go.AddComponent<Tilemap>();
        var r = go.AddComponent<TilemapRenderer>();
        r.sortingOrder = ShadeOrder;
        if (art.Material != null) r.sharedMaterial = art.Material;

        int w = layout.Width, h = layout.Height;
        var dist = new int[w, h];
        var queue = new Queue<Vector2Int>();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                dist[x, y] = layout.IsSolid(x, y) ? int.MaxValue : 0;
                if (dist[x, y] == 0) queue.Enqueue(new Vector2Int(x, y));
            }
        var steps = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (queue.Count > 0)
        {
            Vector2Int c = queue.Dequeue();
            foreach (Vector2Int s in steps)
            {
                Vector2Int n = c + s;
                if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h || dist[n.x, n.y] <= dist[c.x, c.y] + 1) continue;
                dist[n.x, n.y] = dist[c.x, c.y] + 1;
                queue.Enqueue(n);
            }
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int d = dist[x, y];
                if (d < 2) continue;
                map.SetTile(new Vector3Int(x, y, 0), art.Shade[Mathf.Min(d - 2, art.Shade.Length - 1)]);
            }
    }

    // Scattered by a per-cell hash (rebuilding gives the same room): rocks, glowing mushrooms (caves),
    // hanging roots under ceilings, and the odd fern in the FOREGROUND.
    private static void BuildDecor(GameObject parent, RoomLayout layout, Art art)
    {
        var decor = Child(parent, "Decor", Vector3.zero);
        bool cave = layout.Ambience == "cave" || art.Biome != "forest";   // glowing decor, more hanging stuff, no ferns
        int mushroomLights = 0;
        for (int y = 0; y < layout.Height; y++)
            for (int x = 0; x < layout.Width; x++)
            {
                if (!layout.IsSolid(x, y)) continue;
                bool floor = layout.At(x, y + 1) == '.' && y + 1 < layout.Height;
                bool ceiling = layout.At(x, y - 1) == '.' && y > 0;
                if (floor)
                {
                    if (Hash(x, y, 11) % 100 < 7)
                        Sprite(decor, "Rock", art.Rock[Hash(x, y, 12) % art.Rock.Length], new Vector3(x + 0.5f, y + 1.25f, 0f), RockOrder, art);
                    if (cave && Hash(x, y, 13) % 100 < 12)
                    {
                        var m = Sprite(decor, "Mushroom", art.Mushroom[Hash(x, y, 14) % art.Mushroom.Length],
                                       new Vector3(x + 0.3f + (Hash(x, y, 15) % 40) / 100f, y + 1.25f, 0f), MushroomOrder, art);
                        m.GetComponent<SpriteRenderer>().sharedMaterial = art.Unlit;   // they glow
                        if (mushroomLights++ < MaxMushroomLights)
                            PointLight(m, "Glow", m.transform.position + Vector3.up * 0.2f, art.GlowLight, 0.7f, 1.8f, 0.08f);
                    }
                    if (!cave && Hash(x, y, 17) % 100 < 6 && layout.At(x, y + 2) == '.')
                    {
                        var fern = Sprite(decor, "Fern (foreground)", art.Fern[Hash(x, y, 18) % art.Fern.Length],
                                          new Vector3(x + 0.5f, y + 1.35f, 0f), FernOrder, art);
                        if (Hash(x, y, 19) % 2 == 0) fern.GetComponent<SpriteRenderer>().flipX = true;
                    }
                }
                if (ceiling && Hash(x, y, 21) % 100 < (cave ? 30 : 18))
                    Sprite(decor, "Roots", art.Roots[Hash(x, y, 22) % art.Roots.Length], new Vector3(x + 0.5f, y - 0.5f, 0f), RootOrder, art);
            }
    }

    private static readonly (string sprite, float factor, float followY)[] ForestLayers =
        { ("forest_sky", 0.97f, 0.97f), ("forest_hills", 0.88f, 0.93f), ("forest_pines", 0.75f, 0.9f), ("forest_trees", 0.5f, 0.85f) };
    private static readonly (string sprite, float factor, float followY)[] CaveLayers =
        { ("cave_back", 0.9f, 0.95f), ("cave_pillars", 0.6f, 0.88f) };

    private static void BuildBackdrop(GameObject root, RoomLayout layout, Art art)
    {
        var backdrop = Child(root, "Backdrop", Vector3.zero);
        var layers = art.Layers ?? (layout.Ambience == "cave" ? CaveLayers : ForestLayers);
        var centre = new Vector3(layout.Width * 0.5f, layout.Height * 0.5f, 0f);
        for (int i = 0; i < layers.Length; i++)
        {
            if (!art.Backdrop.TryGetValue(layers[i].sprite, out Sprite sprite) || sprite == null) continue;
            var go = Sprite(backdrop, layers[i].sprite, sprite, centre, SkyOrder + i * 5, art);
            go.GetComponent<SpriteRenderer>().sharedMaterial = art.Unlit;   // painted values are final
            go.AddComponent<ParallaxLayer>().Configure(layers[i].factor, layers[i].followY, 0f);
        }
    }

    private static void BuildAtmosphere(GameObject root, RoomLayout layout, Art art)
    {
        var fx = Child(root, "Atmosphere", Vector3.zero);
        var size = new Vector2(layout.Width, layout.Height);
        var centre = new Vector3(layout.Width * 0.5f, layout.Height * 0.5f, 0f);
        if (art.Biome == "cinder")
        {
            AtmosphereFx.Embers(Child(fx, "Rising Embers", new Vector3(centre.x, 0.5f, 0f)).AddComponent<ParticleSystem>(), art.Ember, art.Unlit, size);
            AtmosphereFx.Dust(Child(fx, "Ash", centre).AddComponent<ParticleSystem>(), size, art.Dust, art.Unlit);
            return;
        }
        if (layout.Ambience == "cave" || art.Biome != "forest")
        {
            AtmosphereFx.Dust(Child(fx, "Dust", centre).AddComponent<ParticleSystem>(), size, art.Dust, art.Unlit);
            if (art.Biome == "gloom" || art.Biome == "gateway")
                AtmosphereFx.Fireflies(Child(fx, "Motes", centre).AddComponent<ParticleSystem>(), size, art.Firefly, art.Unlit);
            return;
        }
        // fireflies in the lower part of the room (where Mira walks), leaves from the top
        var low = new Vector2(layout.Width, layout.Height * 0.55f);
        AtmosphereFx.Fireflies(Child(fx, "Fireflies", new Vector3(centre.x, low.y * 0.5f + 1f, 0f)).AddComponent<ParticleSystem>(),
                               low, art.Firefly, art.Unlit);
        AtmosphereFx.Leaves(Child(fx, "Leaves", centre).AddComponent<ParticleSystem>(), size, art.Leaf, art.Unlit);
    }

    // Default ambient light per ambience; a layout's "light:" line overrides it.
    private static void AmbientLight(RoomLayout layout, out Color color, out float intensity)
    {
        bool cave = layout.Ambience == "cave";
        color = cave ? new Color(0.55f, 0.68f, 0.82f) : new Color(0.76f, 0.85f, 0.96f);
        intensity = cave ? 0.5f : 0.85f;
        switch (layout.Biome)
        {
            case "gloom": color = new Color(0.5f, 0.55f, 0.85f); intensity = 0.42f; break;
            case "cinder": color = new Color(1f, 0.72f, 0.55f); intensity = 0.75f; break;
            case "gateway": color = new Color(0.8f, 0.82f, 1f); intensity = 0.8f; break;
        }
        if (layout.Dark)   // Gloom Hollows: almost nothing without the dragon's Candle Light
        {
            color = new Color(0.35f, 0.4f, 0.6f);
            intensity = 0.07f;
        }
        if (RoomLayout.TryParseHex(layout.Light, out float r, out float g, out float b)) color = new Color(r, g, b);
        if (layout.LightIntensity >= 0f) intensity = layout.LightIntensity;
    }

    // Only so the room looks right when edited on its own; Room.Awake turns it off in play (Core has one).
    private static void GlobalLightForEditing(GameObject root, RoomLayout layout)
    {
        AmbientLight(layout, out Color color, out float intensity);
        var go = Child(root, "Global Light (editing only)", Vector3.zero);
        var light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.color = color;
        light.intensity = intensity;
    }

    private static Light2D PointLight(GameObject parent, string name, Vector3 position, Color color, float intensity,
                                      float radius, float flicker)
    {
        var go = Child(parent, name, position);
        var light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.pointLightInnerRadius = radius * 0.08f;
        light.pointLightOuterRadius = radius;
        light.falloffIntensity = 0.6f;
        if (flicker > 0f) go.AddComponent<LightFlicker>().Configure(flicker, 3f);
        return light;
    }

    // =====================================================================
    // Build settings
    // =====================================================================

    public static void UpdateBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        if (File.Exists(PresentationSetupTool.TitleScenePath)) scenes.Add(new EditorBuildSettingsScene(PresentationSetupTool.TitleScenePath, true));   // boots first
        scenes.Add(new EditorBuildSettingsScene(CoreScenePath, true));
        foreach (string file in Directory.GetFiles(RoomScenesFolder, "*.unity"))
            scenes.Add(new EditorBuildSettingsScene(file.Replace('\\', '/'), true));
        foreach (EditorBuildSettingsScene old in EditorBuildSettings.scenes)
            if (!scenes.Exists(s => s.path == old.path) && File.Exists(old.path)) scenes.Add(old);   // keep SampleScene etc.
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // =====================================================================
    // Helpers
    // =====================================================================

    private static GameObject Child(GameObject parent, string name, Vector3 worldPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.position = worldPosition;
        return go;
    }

    private static GameObject Sprite(GameObject parent, string name, Sprite sprite, Vector3 position, int order, Art art)
    {
        var go = Child(parent, name, position);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        if (art.Material != null) sr.sharedMaterial = art.Material;
        return go;
    }

    // Deterministic "random" per cell, so rebuilding a room gives the same decoration.
    private static int Hash(int x, int y, int salt = 0)
    {
        unchecked
        {
            uint h = 2166136261;
            h = (h ^ (uint)x) * 16777619;
            h = (h ^ (uint)y) * 16777619;
            h = (h ^ (uint)salt) * 16777619;
            return (int)(h & 0x7FFFFFFF);
        }
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        return go.TryGetComponent(out T c) ? c : go.AddComponent<T>();
    }

    private static void SetField(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetString(Object target, string field, string value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
