using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Editor-only: Emberway > Setup > Phase 8 Presentation
//   Builds Scenes/Title.unity (camera + TitleScreen with the input actions and a background still) and puts it
//   first in the build list, so a build boots to the title. Pressing Play in a room scene still boots through Core.
public static class PresentationSetupTool
{
    public const string TitleScenePath = "Assets/_Project/Scenes/Title.unity";
    private const string ActionsPath = "Assets/InputSystem_Actions.inputactions";
    private const string BackgroundPath = "Assets/_Project/Resources/Cutscenes/cut_road.png";

    [MenuItem("Emberway/Setup/Phase 8 Presentation")]
    public static void Setup()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string previous = SceneManager.GetActiveScene().path;

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera") { tag = "MainCamera" };
        Camera c = cam.AddComponent<Camera>();
        c.orthographic = true;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.04f, 0.03f, 0.06f);
        cam.AddComponent<AudioListener>();
        cam.transform.position = new Vector3(0f, 0f, -10f);

        var title = new GameObject("Title");
        TitleScreen screen = title.AddComponent<TitleScreen>();
        var so = new SerializedObject(screen);
        so.FindProperty("_actions").objectReferenceValue = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
        so.FindProperty("_background").objectReferenceValue =
            AssetDatabase.LoadAllAssetsAtPath(BackgroundPath).OfType<Sprite>().OrderBy(s => s.name).FirstOrDefault();
        so.ApplyModifiedPropertiesWithoutUndo();

        var events = new GameObject("EventSystem");
        events.AddComponent<UnityEngine.EventSystems.EventSystem>();
        events.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

        EditorSceneManager.SaveScene(scene, TitleScenePath);
        WorldBuilder.UpdateBuildSettings();
        if (!string.IsNullOrEmpty(previous) && System.IO.File.Exists(previous)) EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        Debug.Log("[PresentationSetupTool] Title scene built and set to boot first. Open Scenes/Title.unity and press Play.");
    }
}
