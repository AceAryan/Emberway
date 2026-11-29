using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor-only tool: Emberway > Setup > Player Camera (Cinemachine)
// Sets up a Cinemachine follow camera for the open scene. Safe to run again (it reuses what exists).
public static class CameraSetupTool
{
    private const string CameraName = "CM Player Camera";
    private const string BoundsName = "CameraBounds";   // optional: a GameObject with a PolygonCollider2D limiting the camera

    [MenuItem("Emberway/Setup/Player Camera (Cinemachine)")]
    public static void SetupPlayerCamera()
    {
        Camera mainCamera = Camera.main;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (mainCamera == null || player == null)
        {
            EditorUtility.DisplayDialog("Camera setup", "Needs a camera tagged MainCamera and an object tagged Player in the open scene.", "OK");
            return;
        }

        // 1) The Brain sits on the real Camera and copies the active virtual camera's position/lens every frame.
        if (!mainCamera.TryGetComponent(out CinemachineBrain _))
            Undo.AddComponent<CinemachineBrain>(mainCamera.gameObject);

        // 2) The virtual camera: describes WHAT to film and HOW to follow.
        CinemachineCamera vcam = Object.FindFirstObjectByType<CinemachineCamera>();
        if (vcam == null)
        {
            var go = new GameObject(CameraName);
            Undo.RegisterCreatedObjectUndo(go, "Create " + CameraName);
            vcam = go.AddComponent<CinemachineCamera>();
        }
        Undo.RecordObject(vcam, "Configure " + CameraName);
        vcam.Follow = player.transform;
        LensSettings lens = vcam.Lens;
        lens.OrthographicSize = mainCamera.orthographicSize;   // keep the current zoom
        vcam.Lens = lens;
        vcam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, mainCamera.transform.position.z);

        // 3) Position Composer: smooth follow with a small dead zone and look-ahead.
        if (!vcam.TryGetComponent(out CinemachinePositionComposer composer))
            composer = Undo.AddComponent<CinemachinePositionComposer>(vcam.gameObject);
        Undo.RecordObject(composer, "Configure composer");
        composer.CameraDistance = 10f;
        composer.Damping = new Vector3(0.3f, 0.4f, 0f);          // seconds to catch up (x, y)
        composer.Composition.DeadZone.Enabled = true;            // small moves don't move the camera
        composer.Composition.DeadZone.Size = new Vector2(0.1f, 0.15f);
        composer.Lookahead.Enabled = true;                       // lead slightly in the direction of travel
        composer.Lookahead.Time = 0.2f;
        composer.Lookahead.Smoothing = 8f;

        // 4) Optional confiner: if the scene has a "CameraBounds" collider, keep the camera inside it.
        GameObject bounds = GameObject.Find(BoundsName);
        if (bounds != null && bounds.TryGetComponent(out Collider2D boundsShape))
        {
            if (!vcam.TryGetComponent(out CinemachineConfiner2D confiner))
                confiner = Undo.AddComponent<CinemachineConfiner2D>(vcam.gameObject);
            Undo.RecordObject(confiner, "Configure confiner");
            confiner.BoundingShape2D = boundsShape;
        }

        EditorSceneManager.MarkSceneDirty(player.scene);
        Selection.activeGameObject = vcam.gameObject;
        Debug.Log($"[CameraSetupTool] {vcam.name} follows {player.name}. Save the scene (Ctrl+S) to keep it." +
                  (bounds == null ? $" Tip: add a '{BoundsName}' object with a PolygonCollider2D (Is Trigger) around the level and rerun to confine the camera." : ""));
    }
}
