using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Mood lighting for the world (Core scene; WorldManager adds it):
//   - the scene's GLOBAL Light2D eases to each room's ambient colour / intensity (Room.LightColor, LightIntensity),
//     so caves are darker and point lights (hearths, the dragon, glowing mushrooms) matter;
//   - a runtime post-processing volume: soft bloom (fire, moon and sparks glow) and a light vignette;
//   - 5.6 Polish: per-biome colour grading (split toning: cool/violet/red shadows, warm highlights; a touch of
//     contrast and saturation) and a chromatic-aberration pulse for big moments (RoomLighting.Pulse).
public class RoomLighting : MonoBehaviour
{
    [SerializeField] private float _blendTime = 0.8f;
    [SerializeField] private float _bloomIntensity = 0.7f;
    [SerializeField] private float _bloomThreshold = 0.82f;
    [SerializeField] private float _vignette = 0.28f;

    private Light2D _global;
    private static RoomLighting _instance;
    private SplitToning _split;
    private ColorAdjustments _adjust;
    private ChromaticAberration _chroma;
    private float _pulse;

    // A quick colour-fringe kick on a perfect parry, a posture break or a heavy hit (0..1).
    public static void Pulse(float amount)
    {
        if (_instance != null) _instance._pulse = Mathf.Max(_instance._pulse, Mathf.Clamp01(amount));
    }

    // Per biome: shadow tint, highlight tint, saturation, contrast.
    private static (Color shadows, Color highlights, float sat, float contrast) Grade(string biome) => biome switch
    {
        "gloom" => (new Color(0.42f, 0.36f, 0.75f), new Color(0.62f, 0.85f, 0.85f), 6f, 10f),
        "cinder" => (new Color(0.55f, 0.18f, 0.2f), new Color(1f, 0.7f, 0.35f), 10f, 12f),
        "gateway" => (new Color(0.2f, 0.32f, 0.6f), new Color(0.6f, 1f, 0.85f), 8f, 8f),
        _ => (new Color(0.18f, 0.38f, 0.42f), new Color(1f, 0.82f, 0.55f), 8f, 8f),          // forest
    };
    private Color _fromColor, _toColor;
    private float _fromIntensity, _toIntensity, _t = 1f;

    private void Start()
    {
        foreach (Light2D l in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            if (l.lightType == Light2D.LightType.Global && l.gameObject.scene == gameObject.scene) { _global = l; break; }
        if (_global == null)
        {
            var go = new GameObject("Global Light 2D");
            go.transform.SetParent(transform, false);
            _global = go.AddComponent<Light2D>();
            _global.lightType = Light2D.LightType.Global;
        }
        _toColor = _global.color;
        _toIntensity = _global.intensity;
        CreatePostProcessing();
        if (Room.Current != null) Apply(Room.Current, true);
    }

    private void OnEnable() => EventBus<RoomEnteredEvent>.Subscribe(OnRoomEntered);
    private void OnDisable() => EventBus<RoomEnteredEvent>.Unsubscribe(OnRoomEntered);

    private void OnRoomEntered(RoomEnteredEvent e)
    {
        if (Room.Current != null) Apply(Room.Current, false);
    }

    private void Apply(Room room, bool instant)
    {
        ApplyGrade(room);
        if (_global == null) return;
        _fromColor = _global.color;
        _fromIntensity = _global.intensity;
        _toColor = room.LightColor;
        _toIntensity = room.LightIntensity;
        _t = instant ? 1f : 0f;
        if (instant) Set(1f);
    }

    private void ApplyGrade(Room room)
    {
        if (_split == null) return;
        string music = room.Music ?? "";
        string biome = music.StartsWith("mus_") ? music.Substring(4) : "forest";
        var g = Grade(biome);
        // grey = no tint; blending halfway keeps the grade a mood, not a filter
        Color grey = new Color(0.5f, 0.5f, 0.5f);
        _split.shadows.Override(Color.Lerp(grey, g.shadows, 0.45f));
        _split.highlights.Override(Color.Lerp(grey, g.highlights, 0.4f));
        _split.balance.Override(-10f);
        _adjust.saturation.Override(g.sat);
        _adjust.contrast.Override(g.contrast);
    }

    private void OnDestroy() { if (_instance == this) _instance = null; }

    private void LateUpdate()
    {
        if (_chroma == null) return;
        _pulse = Mathf.Max(0f, _pulse - Time.unscaledDeltaTime * 3.5f);
        _chroma.intensity.Override(_pulse * 0.8f);
    }

    private void Update()
    {
        if (_t >= 1f || _global == null) return;
        _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime / _blendTime);
        Set(Mathf.SmoothStep(0f, 1f, _t));
    }

    private void Set(float k)
    {
        _global.color = Color.Lerp(_fromColor, _toColor, k);
        _global.intensity = Mathf.Lerp(_fromIntensity, _toIntensity, k);
    }

    private void CreatePostProcessing()
    {
        Camera cam = Camera.main;
        if (cam != null && cam.TryGetComponent(out UniversalAdditionalCameraData data)) data.renderPostProcessing = true;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        Bloom bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(_bloomIntensity);
        bloom.threshold.Override(_bloomThreshold);
        bloom.scatter.Override(0.65f);
        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(_vignette);
        vignette.smoothness.Override(0.45f);
        vignette.color.Override(new Color(0.06f, 0.04f, 0.07f));   // palette OUTLINE-ish, warm dark
        _split = profile.Add<SplitToning>(true);
        _adjust = profile.Add<ColorAdjustments>(true);
        _chroma = profile.Add<ChromaticAberration>(true);
        _chroma.intensity.Override(0f);
        _instance = this;

        var go = new GameObject("PostProcessing");
        go.transform.SetParent(transform, false);
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.sharedProfile = profile;
    }
}
