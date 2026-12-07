using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Mood lighting for the world (Core scene; WorldManager adds it):
//   - the scene's GLOBAL Light2D eases to each room's ambient colour / intensity (Room.LightColor, LightIntensity),
//     so caves are darker and point lights (hearths, the dragon, glowing mushrooms) matter;
//   - a runtime post-processing volume: soft bloom (fire, moon and sparks glow) and a light vignette.
public class RoomLighting : MonoBehaviour
{
    [SerializeField] private float _blendTime = 0.8f;
    [SerializeField] private float _bloomIntensity = 0.7f;
    [SerializeField] private float _bloomThreshold = 0.82f;
    [SerializeField] private float _vignette = 0.28f;

    private Light2D _global;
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
        if (_global == null) return;
        _fromColor = _global.color;
        _fromIntensity = _global.intensity;
        _toColor = room.LightColor;
        _toIntensity = room.LightIntensity;
        _t = instant ? 1f : 0f;
        if (instant) Set(1f);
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

        var go = new GameObject("PostProcessing");
        go.transform.SetParent(transform, false);
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.sharedProfile = profile;
    }
}
