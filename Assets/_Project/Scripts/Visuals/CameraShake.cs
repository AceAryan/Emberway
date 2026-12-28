using UnityEngine;
using UnityEngine.Rendering;

// Screen shake without fighting Cinemachine: the camera is nudged just before it renders and put back
// right after, so Cinemachine never sees the offset. CameraShake.Shake(duration, amplitude) from anywhere.
// Intensity is the player's setting (0 = off, Phase 8 options menu).
public static class CameraShake
{
    public static float Intensity = 1f;

    private static float _timeLeft, _duration, _amplitude;
    private static Vector3 _applied;
    private static bool _hooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _timeLeft = 0f;
        _hooked = false;
    }

    public static void Shake(float duration, float amplitude)
    {
        if (Intensity <= 0f) return;
        if (_timeLeft > 0f && amplitude * Intensity < _amplitude * (_timeLeft / Mathf.Max(0.0001f, _duration))) return;
        _duration = _timeLeft = duration;
        _amplitude = amplitude * Intensity;
        if (_hooked) return;
        _hooked = true;
        RenderPipelineManager.beginCameraRendering += Begin;
        RenderPipelineManager.endCameraRendering += End;
    }

    private static void Begin(ScriptableRenderContext ctx, Camera cam)
    {
        if (cam.cameraType != CameraType.Game || cam != Camera.main) return;
        _applied = Vector3.zero;
        if (_timeLeft <= 0f) return;
        _timeLeft -= Time.unscaledDeltaTime;
        float k = _amplitude * Mathf.Clamp01(_timeLeft / _duration);
        float t = Time.unscaledTime * 45f;
        _applied = new Vector3((Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f * k, (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * k, 0f);
        cam.transform.position += _applied;
    }

    private static void End(ScriptableRenderContext ctx, Camera cam)
    {
        if (cam.cameraType != CameraType.Game || cam != Camera.main || _applied == Vector3.zero) return;
        cam.transform.position -= _applied;
        _applied = Vector3.zero;
    }
}
