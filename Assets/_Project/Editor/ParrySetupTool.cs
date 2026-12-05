using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor-only tool: Emberway > Setup > Phase 3 Parry & Posture
//  1. Parry animation clip + "Parry" trigger in Player.controller (reuses CombatSetupTool).
//  2. CombatFx asset (Resources) with the parry / posture-break effect sprites.
//  3. HUD: recoverable-heart sprite on the hearts, and an ember pip row under them.
//  4. Combo posture damage on the player (10 / 10 / 25), PostureComponent on every enemy in the scene.
// Safe to rerun.
public static class ParrySetupTool
{
    private const string FxFolder = "Assets/Art/Sprites/FX/";
    private const string UiFolder = "Assets/Art/Sprites/UI/";
    private const string ResourcesFolder = "Assets/_Project/Resources";
    private const string CombatFxPath = ResourcesFolder + "/CombatFx.asset";
    private static readonly float[] ComboPosture = { 10f, 10f, 25f };

    [MenuItem("Emberway/Setup/Phase 3 Parry & Posture")]
    public static void Setup()
    {
        CombatSetupTool.WireActionClips(new[] { ("Parry", "mira_parry.png", 12f, "Parry") });   // 3 frames = 0.25 s
        SetupCombatFx();
        SetupHud();
        SetupPlayer();
        SetupEnemies();

        AssetDatabase.SaveAssets();
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[ParrySetupTool] Parry animation, CombatFx, recoverable hearts, ember HUD, combo posture and enemy posture set up. Scene saved.");
    }

    private static void SetupCombatFx()
    {
        if (!AssetDatabase.IsValidFolder(ResourcesFolder))
            AssetDatabase.CreateFolder(Path.GetDirectoryName(ResourcesFolder).Replace('\\', '/'), Path.GetFileName(ResourcesFolder));

        var fx = AssetDatabase.LoadAssetAtPath<CombatFx>(CombatFxPath);
        if (fx == null)
        {
            fx = ScriptableObject.CreateInstance<CombatFx>();
            AssetDatabase.CreateAsset(fx, CombatFxPath);
        }
        fx.PerfectParry = CombatSetupTool.LoadFrames(FxFolder + "fx_parry_perfect.png");
        fx.ImperfectParry = CombatSetupTool.LoadFrames(FxFolder + "fx_parry_imperfect.png");
        fx.PostureBreak = CombatSetupTool.LoadFrames(FxFolder + "fx_posture_break.png");
        fx.Fps = 20f;
        EditorUtility.SetDirty(fx);

        if (fx.PerfectParry.Length == 0)
            Debug.LogError("[ParrySetupTool] FX sprites missing. Run Tools/ArtGen/build.py and let Unity import.");
    }

    private static void SetupHud()
    {
        GameObject hud = GameObject.Find("HUD");
        if (hud == null)
        {
            Debug.LogError("[ParrySetupTool] No HUD in the scene. Run 'Phase 2 Combat' setup first.");
            return;
        }

        // Recoverable heart sprite on the existing hearts.
        Transform hearts = hud.transform.Find("Hearts");
        if (hearts != null && hearts.TryGetComponent(out HealthHUD healthHud))
        {
            var so = new SerializedObject(healthHud);
            Sprite[] recoverable = CombatSetupTool.LoadFrames(UiFolder + "ui_heart_recoverable.png");
            if (recoverable.Length > 0) so.FindProperty("_recoverableHeart").objectReferenceValue = recoverable[0];
            so.ApplyModifiedProperties();
        }

        // Ember row under the hearts.
        Transform embers = hud.transform.Find("Embers");
        if (embers == null)
        {
            var go = new GameObject("Embers", typeof(RectTransform), typeof(EmberHUD));
            Undo.RegisterCreatedObjectUndo(go, "Create Embers");
            go.transform.SetParent(hud.transform, false);
            embers = go.transform;
        }
        var rt = (RectTransform)embers;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(12f, -38f);   // just below the 24-unit-tall hearts
        rt.sizeDelta = new Vector2(120f, 24f);

        Sprite[] pips = CombatSetupTool.LoadFrames(UiFolder + "ui_ember.png");
        var ember = new SerializedObject(embers.GetComponent<EmberHUD>());
        if (pips.Length >= 2)
        {
            ember.FindProperty("_fullPip").objectReferenceValue = pips[0];
            ember.FindProperty("_emptyPip").objectReferenceValue = pips[1];
        }
        ember.ApplyModifiedProperties();
    }

    // Existing scene data was saved before AttackStep had PostureDamage, so set the intended values.
    private static void SetupPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null || !player.TryGetComponent(out PlayerController controller)) return;

        var so = new SerializedObject(controller);
        SerializedProperty combo = so.FindProperty("_combo");
        for (int i = 0; i < combo.arraySize && i < ComboPosture.Length; i++)
            combo.GetArrayElementAtIndex(i).FindPropertyRelative("PostureDamage").floatValue = ComboPosture[i];
        so.ApplyModifiedProperties();
    }

    // Enemies add PostureComponent at runtime anyway; adding it in the scene makes it tunable in the Inspector.
    private static void SetupEnemies()
    {
        foreach (Enemy enemy in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            if (!enemy.TryGetComponent(out PostureComponent _))
                Undo.AddComponent<PostureComponent>(enemy.gameObject);
    }
}
