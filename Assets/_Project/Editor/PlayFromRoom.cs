using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Press Play while a ROOM scene is open: the game boots through Core (player, camera, managers)
// and starts in that room. Any other scene (SampleScene, Core) plays normally.
[InitializeOnLoad]
public static class PlayFromRoom
{
    static PlayFromRoom()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.ExitingEditMode) Prepare();
        else if (change == PlayModeStateChange.EnteredEditMode) EditorSceneManager.playModeStartScene = null;
    }

    private static void Prepare()
    {
        Scene active = SceneManager.GetActiveScene();
        bool isRoom = false;
        foreach (GameObject root in active.GetRootGameObjects())
            if (root.TryGetComponent(out Room _)) isRoom = true;

        var core = AssetDatabase.LoadAssetAtPath<SceneAsset>(WorldBuilder.CoreScenePath);
        if (isRoom && core != null)
        {
            EditorSceneManager.playModeStartScene = core;
            SessionState.SetString(WorldManager.DevStartRoomKey, active.name);
            Debug.Log($"[PlayFromRoom] Booting through Core, starting in '{active.name}'.");
        }
        else
        {
            EditorSceneManager.playModeStartScene = null;
            SessionState.EraseString(WorldManager.DevStartRoomKey);
        }
    }
}
