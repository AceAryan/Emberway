using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Editor-only tool: Emberway > Setup > Phase 2 Combat (Animations + HUD)
//  1. Builds Attack2 / Attack3 / Hurt animation clips from Mira's sprite sheets and wires them into
//     Player.controller (trigger parameters, Any State transitions, return to Idle).
//  2. Sets the player's max health.
//  3. Creates the heart HUD canvas.
// Safe to rerun: existing clips, states, transitions and HUD objects are reused.
public static class CombatSetupTool
{
    private const string PlayerArt = "Assets/Art/Sprites/Player/";
    private const string ControllerPath = PlayerArt + "Player.controller";
    private const string HeartsPath = "Assets/Art/Sprites/UI/ui_hearts.png";
    private const int PlayerMaxHealth = 5;

    // (clip/state name, sprite sheet, frames per second, Animator trigger)
    private static readonly (string name, string sheet, float fps, string trigger)[] ActionClips =
    {
        ("Attack2", "mira_attack2.png", 16f, "Attack2"),   // 4 frames = 0.25 s  (combo hit 2)
        ("Attack3", "mira_attack3.png", 16f, "Attack3"),   // 6 frames = 0.375 s (finisher)
        ("Hurt",    "mira_hurt.png",     8f, "Hurt"),      // 2 frames = 0.25 s
    };

    [MenuItem("Emberway/Setup/Phase 2 Combat (Animations + HUD)")]
    public static void Setup()
    {
        SetupAnimations();

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && player.TryGetComponent(out HealthComponent health))
        {
            var so = new SerializedObject(health);
            so.FindProperty("_maxHealth").intValue = PlayerMaxHealth;
            so.ApplyModifiedProperties();
        }

        SetupHud();

        AssetDatabase.SaveAssets();
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[CombatSetupTool] Combo/hurt animations wired, player max health = {PlayerMaxHealth}, heart HUD created. Scene saved.");
    }

    // ---------------- animations ----------------

    private static void SetupAnimations() => WireActionClips(ActionClips);

    // Builds clips from sprite sheets and wires them as one-shot actions: trigger parameter,
    // instant Any State transition in, return to Idle when finished. Reused by later setup tools.
    internal static void WireActionClips((string name, string sheet, float fps, string trigger)[] clips)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError($"[CombatSetupTool] Animator controller not found at {ControllerPath}");
            return;
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idle = FindState(sm, "Idle");

        // Sprite animations can't blend: make every Any State transition switch instantly.
        foreach (AnimatorStateTransition t in sm.anyStateTransitions)
            t.duration = 0f;

        float y = 70f * sm.states.Length;   // place new states below the existing ones in the graph
        foreach (var (name, sheet, fps, trigger) in clips)
        {
            Sprite[] frames = LoadFrames(PlayerArt + sheet);
            if (frames.Length == 0)
            {
                Debug.LogError($"[CombatSetupTool] No sprites in {PlayerArt + sheet}. Run Tools/ArtGen/build.py and let Unity import.");
                continue;
            }

            AnimationClip clip = CreateOrUpdateClip(PlayerArt + name + ".anim", frames, fps);

            if (!controller.parameters.Any(p => p.name == trigger))
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);

            AnimatorState state = FindState(sm, name) ?? sm.AddState(name, new Vector3(550f, y, 0f));
            state.motion = clip;
            y += 70f;

            // Any State --trigger--> state (instant)
            if (!sm.anyStateTransitions.Any(t => t.destinationState == state))
            {
                AnimatorStateTransition enter = sm.AddAnyStateTransition(state);
                enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
                enter.hasExitTime = false;
                enter.duration = 0f;
                enter.canTransitionToSelf = false;
            }

            // state --(clip finished)--> Idle; Idle's own transitions take over from there.
            if (idle != null && !state.transitions.Any(t => t.destinationState == idle))
            {
                AnimatorStateTransition back = state.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = 1f;
                back.duration = 0f;
            }
        }
        EditorUtility.SetDirty(controller);
    }

    internal static Sprite[] LoadFrames(string sheetPath)
    {
        // Sprites are named <sheet>_<index>; sort numerically so _10 comes after _9.
        return AssetDatabase.LoadAllAssetsAtPath(sheetPath)
            .OfType<Sprite>()
            .OrderBy(s => int.TryParse(s.name.Substring(s.name.LastIndexOf('_') + 1), out int i) ? i : 0)
            .ToArray();
    }

    private static AnimationClip CreateOrUpdateClip(string path, Sprite[] frames, float fps)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        clip.frameRate = fps;

        // One key per frame, plus a final key so the last frame is held for a full frame.
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };

        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;   // one-shot actions
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorState FindState(AnimatorStateMachine sm, string name) =>
        sm.states.Select(s => s.state).FirstOrDefault(s => s.name == name);

    // ---------------- HUD ----------------

    private static void SetupHud()
    {
        Sprite[] hearts = LoadFrames(HeartsPath);
        if (hearts.Length < 2)
        {
            Debug.LogError($"[CombatSetupTool] Heart sprites not found at {HeartsPath}.");
            return;
        }

        GameObject canvasGo = GameObject.Find("HUD");
        if (canvasGo == null)
        {
            canvasGo = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            Undo.RegisterCreatedObjectUndo(canvasGo, "Create HUD");
        }
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        canvas.pixelPerfect = true;

        // 640x360 reference = a 16:9 pixel-art "virtual screen"; UI scales with the real resolution.
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(640f, 360f);
        scaler.matchWidthOrHeight = 0.5f;

        Transform heartsT = canvasGo.transform.Find("Hearts");
        if (heartsT == null)
        {
            var go = new GameObject("Hearts", typeof(RectTransform), typeof(HealthHUD));
            Undo.RegisterCreatedObjectUndo(go, "Create Hearts");
            go.transform.SetParent(canvasGo.transform, false);
            heartsT = go.transform;
        }
        var rt = (RectTransform)heartsT;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);   // top-left corner
        rt.anchoredPosition = new Vector2(10f, -10f);
        rt.sizeDelta = new Vector2(200f, 30f);

        var hud = new SerializedObject(heartsT.GetComponent<HealthHUD>());
        hud.FindProperty("_fullHeart").objectReferenceValue = hearts[0];
        hud.FindProperty("_emptyHeart").objectReferenceValue = hearts[1];
        hud.ApplyModifiedProperties();
    }
}
