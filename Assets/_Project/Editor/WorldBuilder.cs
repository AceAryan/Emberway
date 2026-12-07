using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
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

    // Sorting orders (see CLAUDE.md): far trees -20, trees -10, hut -5, bushes/signs -1, ground 0,
    // grass/planks 1, thorns/hearth 2, enemies 3, dragon 4, Mira 5, projectiles 30, effects 40, prompts 45.
    private const int FarTreeOrder = -20, TreeOrder = -10, HutOrder = -5, BackPropOrder = -1, GroundOrder = 0,
                      GrassOrder = 1, PlankOrder = 1, ThornOrder = 2, HearthOrder = 2, PromptOrder = 45, TextOrder = 50;

    private class Art
    {
        public Tile[] Ground;
        public Sprite[] Plank, Thorns, Bush, Grass, Prompt;
        public Sprite Tree, FarTree, Hut, Sign;
        public SpriteAnimationSet Hearth;
        public Material Material;
    }

    // =====================================================================
    // Menu
    // =====================================================================

    [MenuItem("Emberway/Setup/Phase 5 World")]
    public static void Setup()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (LoadArt() == null) return;   // creates/updates tiles and the hearth set, checks the art exists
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
        string open = SceneManager.GetActiveScene().path;
        int rooms = BuildAllRooms();
        UpdateBuildSettings();
        if (!string.IsNullOrEmpty(open) && File.Exists(open)) EditorSceneManager.OpenScene(open, OpenSceneMode.Single);
        Debug.Log($"[WorldBuilder] Rebuilt {rooms} rooms.");
    }

    [MenuItem("Emberway/World/Delete Save")]
    public static void DeleteSave()
    {
        new SaveStore(Application.persistentDataPath).Delete(0);
        Debug.Log($"[WorldBuilder] Save deleted ({Application.persistentDataPath}). Next Play starts a new game.");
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
        };
        Sprite[] ground = CombatSetupTool.LoadFrames(ForestArt + "forest_ground.png");
        if (ground.Length != 32 || art.Plank.Length != 3 || art.Tree == null)
        {
            Debug.LogError("[WorldBuilder] Forest sprites missing. Run python Tools/ArtGen/build.py and let Unity import them.");
            return null;
        }
        EnsureFolder(TilesFolder);
        art.Ground = new Tile[ground.Length];
        for (int i = 0; i < ground.Length; i++)
            art.Ground[i] = TileFor($"{TilesFolder}/forest_ground_{i:00}.asset", ground[i]);
        art.Hearth = BuildHearthSet();
        AssetDatabase.SaveAssets();
        return art;
    }

    private static Sprite First(string path)
    {
        Sprite[] s = CombatSetupTool.LoadFrames(path);
        return s.Length > 0 ? s[0] : null;
    }

    private static Tile TileFor(string path, Sprite sprite)
    {
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, path);
        }
        tile.sprite = sprite;
        tile.colliderType = Tile.ColliderType.Grid;   // full square collider whatever the sprite's shape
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
        return built;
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
                    case 'u': Sprite(props, "Hut", art.Hut, new Vector3(x + 0.5f, y + 2f, 0f), HutOrder, art); break;
                    case '|': Sprite(props, "Tree", art.Tree, new Vector3(x + 0.5f, y + 3f, 0f), TreeOrder, art); break;
                    case '!': Sprite(props, "FarTree", art.FarTree, new Vector3(x + 0.5f, y + 3f, 0f), FarTreeOrder, art); break;
                    case 'b': Sprite(props, "Bush", art.Bush[Hash(x, y) % art.Bush.Length], new Vector3(x + 0.5f, y + 0.5f, 0f), BackPropOrder, art); break;
                    case 'h': PlaceEnemy(enemies, EnemySetupTool.HoundPrefab, "Hound", x, y); break;
                    case 't': PlaceEnemy(enemies, EnemySetupTool.TrapperPrefab, "Trapper", x, y); break;
                    case 'g': PlaceEnemy(enemies, EnemySetupTool.GunnerPrefab, "Gunner", x, y); break;
                    default:
                        if (char.IsDigit(c) && layout.Signs.TryGetValue(c, out string text))
                            BuildSign(props, text, x, y, art);
                        else if (char.IsDigit(c) && layout.Notices.TryGetValue(c, out string notice))
                            BuildNoticeZone(props, c, notice, x, y);
                        break;
                }
            }
        }

        RoomDoor firstDoor = null;
        foreach (RoomLayout.Door d in layout.Doors)
        {
            RoomDoor door = BuildDoor(doors, layout, d);
            if (firstDoor == null) firstDoor = door;
        }
        if (spawn == null)   // no '@': start at the first door's arrival point
        {
            Vector3 p = firstDoor != null ? (Vector3)firstDoor.SpawnPoint : new Vector3(layout.Width * 0.5f, layout.Height * 0.5f, 0f);
            spawn = Child(root, "Spawn", p).transform;
        }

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
        go.AddComponent<Hearth>().Configure(id, prompt.GetComponent<SpriteRenderer>(), art.Prompt, new Vector2(side * 1f, 0.1f));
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

    private static void PlaceEnemy(GameObject parent, string prefab, string name, int x, int y)
    {
        GameObject e = EnemySetupTool.InstantiatePrefab(prefab, parent.transform);
        if (e == null) return;
        e.name = name;
        float bottom = e.TryGetComponent(out BoxCollider2D box) ? box.offset.y - box.size.y * 0.5f : -0.5f;
        e.transform.position = new Vector3(x + 0.5f, y - bottom + 0.02f, 0f);
    }

    // =====================================================================
    // Build settings
    // =====================================================================

    private static void UpdateBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(CoreScenePath, true) };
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
