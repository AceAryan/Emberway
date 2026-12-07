using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor-only tool: Emberway > Setup > Build Test Course
// Builds a movement/combat test course to the right of the existing "Ground" in the open scene.
// Sections 1-5 test movement (Phases 0-1), 4 also the hound, 6 the hunters and the dragon (Phase 4).
// Enemies come from the Phase 4 prefabs. Rerunning replaces the previous course; Ctrl+Z undoes it.
//
// Numbers are derived from the player's tuning (jumpForce 16, gravity 20 x scale 3, move speed 8):
//   full jump ~2.1 units high, tap-hop ~0.5, jump alone clears a ~3.8 gap, dash adds ~2.7.
public static class TestCourseBuilder
{
    private const string RootName = "TestCourse";

    private static readonly Color Floor = new Color(0.42f, 0.27f, 0.19f);     // palette BOOT #6b4430
    private static readonly Color Step = new Color(0.95f, 0.76f, 0.31f);      // palette ROBE #f2c14e
    private static readonly Color Recovery = new Color(0.44f, 0.48f, 0.23f);  // mossy green
    private static readonly Color Pit = new Color(0.23f, 0.18f, 0.27f);       // dark plum
    private static readonly Color Wall = new Color(0.33f, 0.29f, 0.25f);

    [MenuItem("Emberway/Setup/Build Test Course")]
    public static void Build()
    {
        GameObject ground = GameObject.Find("Ground");
        if (ground == null || !ground.TryGetComponent(out SpriteRenderer groundSprite))
        {
            EditorUtility.DisplayDialog("Test course", "Needs a GameObject named 'Ground' with a SpriteRenderer in the open scene (it is used as the platform template).", "OK");
            return;
        }

        GameObject old = GameObject.Find(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old);

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build Test Course");

        Bounds g = groundSprite.bounds;
        float L = g.min.x, R = g.max.x, Y0 = g.max.y;   // left edge, right edge, floor top of the existing ground

        // ---- walls and pit ----
        Block(root, ground, "Wall Left", L - 1f, L, Y0 + 9f, 15f, Wall);
        Block(root, ground, "Pit Floor", L - 1f, R + 65f, Y0 - 5f, 1f, Pit);

        // ---- 1: coyote gap (3 units: easy jump, but jumping LATE off the edge needs coyote time) ----
        Block(root, ground, "1 Floor", R + 3f, R + 11f, Y0, 1f, Floor);
        Block(root, ground, "1 Recovery Low", R + 0.5f, R + 1.5f, Y0 - 3.4f, 0.5f, Recovery);
        Block(root, ground, "1 Recovery High", R + 1.5f, R + 2.5f, Y0 - 1.8f, 0.5f, Recovery);
        Sign(root, "1  COYOTE TIME\nrun off the edge, THEN press jump", R + 1.5f, Y0 + 3.2f);

        // ---- 2: variable jump height (tap ~0.5 high, hold ~2.1 high) ----
        Block(root, ground, "2 Step Low (hold jump)", R + 5f, R + 6.5f, Y0 + 1.2f, 1.2f, Step);
        Block(root, ground, "2 Step High (full jump)", R + 8f, R + 9.5f, Y0 + 1.9f, 1.9f, Step);
        Sign(root, "2  TAP = small hop  /  HOLD = full jump\nthe yellow steps need a held jump", R + 7.25f, Y0 + 4.6f);

        // ---- 3: dash gap (5.5 units: too far to jump, jump + air dash makes it) ----
        Block(root, ground, "3 Floor", R + 16.5f, R + 30f, Y0, 1f, Floor);
        Block(root, ground, "3 Recovery Low", R + 12f, R + 13.5f, Y0 - 3.4f, 0.5f, Recovery);
        Block(root, ground, "3 Recovery High", R + 14f, R + 15.5f, Y0 - 1.8f, 0.5f, Recovery);
        Sign(root, "3  DASH GAP\njump, then SHIFT in mid-air", R + 13.75f, Y0 + 3.2f);

        // ---- 4: hounds ----
        Enemy(root, EnemySetupTool.HoundPrefab, "4 Hound A", R + 20f, Y0);
        Enemy(root, EnemySetupTool.HoundPrefab, "4 Hound B", R + 25f, Y0);
        Sign(root, "4  HOUNDS\nyellow glint = PARRY the lunge (right click)", R + 22.5f, Y0 + 3.2f);

        // ---- 5: tower (zig-zag climb: jump buffer + vertical camera follow) ----
        Block(root, ground, "5 Tower 1", R + 31f, R + 33f, Y0 + 1.6f, 0.5f, Step);
        Block(root, ground, "5 Tower 2", R + 34f, R + 36f, Y0 + 3.2f, 0.5f, Step);
        Block(root, ground, "5 Tower 3", R + 31f, R + 33f, Y0 + 4.8f, 0.5f, Step);
        Block(root, ground, "5 Tower 4", R + 34f, R + 36f, Y0 + 6.4f, 0.5f, Step);
        Block(root, ground, "5 Tower Summit", R + 31f, R + 33f, Y0 + 8.0f, 0.5f, Step);
        Block(root, ground, "5 Recovery Low", R + 34f, R + 36f, Y0 - 3.4f, 0.5f, Recovery);   // climb back from the pit
        Block(root, ground, "5 Recovery Mid", R + 31f, R + 33f, Y0 - 1.8f, 0.5f, Recovery);
        Block(root, ground, "5 Recovery High", R + 34f, R + 36f, Y0, 0.5f, Recovery);
        Sign(root, "5  TOWER\npress jump just BEFORE landing (buffer)", R + 33.5f, Y0 + 10.2f);

        // ---- 6: hunter camp (Phase 4) ----
        Block(root, ground, "6 Floor", R + 36f, R + 64f, Y0, 1f, Floor);
        Block(root, ground, "6 Cover", R + 48f, R + 50f, Y0 + 1.3f, 0.5f, Step);
        Enemy(root, EnemySetupTool.TrapperPrefab, "6 Trapper", R + 45f, Y0);
        Enemy(root, EnemySetupTool.GunnerPrefab, "6 Gunner", R + 57f, Y0);
        Sign(root, "6  HUNTER CAMP\nTrapper: parry or dodge the net, mash to escape it,\nHIT the net to free the dragon", R + 44f, Y0 + 4.2f);
        Sign(root, "Gunner: parry shots back at him\nRED glint = unblockable, DASH through it", R + 57f, Y0 + 4.2f);
        Block(root, ground, "Wall Right", R + 64f, R + 65f, Y0 + 11f, 17f, Wall);

        Sign(root, "SPACE jump   SHIFT dash   LEFT CLICK attack   RIGHT CLICK parry", (L + R) * 0.5f, Y0 + 4f);

        // ---- camera bounds (used by the Cinemachine confiner) ----
        var bounds = new GameObject("CameraBounds");
        bounds.transform.SetParent(root.transform, false);
        bounds.layer = 2;   // Ignore Raycast
        var poly = bounds.AddComponent<PolygonCollider2D>();
        poly.isTrigger = true;
        float bx0 = L - 1f, bx1 = R + 65f, by0 = Y0 - 6f, by1 = Y0 + 13f;
        poly.points = new[] { new Vector2(bx0, by0), new Vector2(bx1, by0), new Vector2(bx1, by1), new Vector2(bx0, by1) };

        // Re-run the camera setup so the confiner picks up the new bounds.
        CameraSetupTool.SetupPlayerCamera();

        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorSceneManager.SaveScene(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("[TestCourseBuilder] Test course built and scene saved. Run right from the start: sections 1-5.");
    }

    // Platform from x0..x1 whose TOP is at `top`, `height` thick. Copies the template (sprite, collider, Ground layer).
    private static void Block(GameObject root, GameObject template, string name, float x0, float x1, float top, float height, Color color)
    {
        GameObject b = Object.Instantiate(template, root.transform);
        b.name = name;
        b.transform.position = new Vector3((x0 + x1) * 0.5f, top - height * 0.5f, 0f);
        b.transform.localScale = new Vector3(x1 - x0, height, 1f);
        b.GetComponent<SpriteRenderer>().color = color;
    }

    // Prefab instance standing on the floor (its collider's bottom edge on `floorTop`).
    private static void Enemy(GameObject root, string prefabPath, string name, float x, float floorTop)
    {
        GameObject e = EnemySetupTool.InstantiatePrefab(prefabPath, root.transform);
        if (e == null) return;
        e.name = name;
        float bottom = e.TryGetComponent(out BoxCollider2D box) ? box.offset.y - box.size.y * 0.5f : -0.5f;
        e.transform.position = new Vector3(x, floorTop - bottom + 0.02f, 0f);
    }

    private static void Sign(GameObject root, string text, float x, float y)
    {
        var go = new GameObject("Sign");
        go.transform.SetParent(root.transform, false);
        go.transform.position = new Vector3(x, y, 0f);
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontSize = 48;
        tm.characterSize = 0.06f;
        tm.color = new Color(1f, 0.96f, 0.76f);   // palette SPARK
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = tm.font.material;
        mr.sortingOrder = 50;
    }
}
