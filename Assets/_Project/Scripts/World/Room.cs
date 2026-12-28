using UnityEngine;

// Root component of a room scene. The WorldManager uses it to place Mira, limit the camera and
// colour the background. Rooms are built from text layouts by Emberway > Setup > Phase 5 World.
public class Room : MonoBehaviour
{
    // The room currently loaded (one at a time).
    public static Room Current { get; private set; }

    [Tooltip("Must equal the scene name: doors and saves refer to rooms by it.")]
    [SerializeField] private string _roomId;
    [Tooltip("Camera confiner shape (trigger, covers the whole room).")]
    [SerializeField] private PolygonCollider2D _cameraBounds;
    [Tooltip("Where a new game / 'play this room' starts.")]
    [SerializeField] private Transform _defaultSpawn;
    [SerializeField] private Color _background = new Color(0.106f, 0.169f, 0.157f);

    public string RoomId => _roomId;
    public PolygonCollider2D CameraBounds => _cameraBounds;
    public Color Background => _background;
    [Tooltip("Ambience bed: Resources/Audio/Ambience/amb_<name> (forest, cave...).")]
    [SerializeField] private string _ambience = "forest";
    public string Ambience => _ambience;

    // Phase 6: a dark room (Gloom Hollows). Nearly black without the dragon's Candle Light.
    [SerializeField] private bool _dark;
    public bool IsDark => _dark;
    public void SetDark(bool dark) => _dark = dark;
    public void SetAmbience(string ambience) => _ambience = ambience;

    [Tooltip("Phase 8: music loop, Resources/Audio/Music/<id> (mus_forest, mus_gloom...). Empty = keep the current one.")]
    [SerializeField] private string _music = "mus_forest";
    public string Music => _music;
    public void SetMusic(string music) => _music = music;

    [Tooltip("Global 2D light in this room (RoomLighting eases to it on entry).")]
    [SerializeField] private Color _lightColor = new Color(0.76f, 0.85f, 0.96f);
    [SerializeField] private float _lightIntensity = 0.85f;
    public Color LightColor => _lightColor;
    public float LightIntensity => _lightIntensity;

    public void SetLighting(Color color, float intensity)
    {
        _lightColor = color;
        _lightIntensity = intensity;
    }
    public Vector2 DefaultSpawn => _defaultSpawn != null ? (Vector2)_defaultSpawn.position : (Vector2)transform.position;

    // World-space rectangle of the room (from the camera bounds).
    public Rect Area
    {
        get
        {
            if (_cameraBounds == null) return new Rect(transform.position, Vector2.one);
            Bounds b = _cameraBounds.bounds;
            return new Rect(b.min, b.size);
        }
    }

    public void Configure(string roomId, PolygonCollider2D bounds, Transform spawn, Color background)
    {
        _roomId = roomId;
        _cameraBounds = bounds;
        _defaultSpawn = spawn;
        _background = background;
    }

    private void Start()
    {
        // Safety net: a merged (composite) ground collider saved without geometry would mean no floor.
        foreach (CompositeCollider2D c in GetComponentsInChildren<CompositeCollider2D>())
        {
            if (c.pathCount > 0) continue;
            if (c.TryGetComponent(out UnityEngine.Tilemaps.TilemapCollider2D tiles)) tiles.ProcessTilemapChanges();
            c.GenerateGeometry();
        }
    }

    private void Awake()
    {
        // Rooms carry a global light only so they look right when edited on their own. In play, Core's
        // global light (RoomLighting) is the one that counts: two would add up.
        foreach (var light in GetComponentsInChildren<UnityEngine.Rendering.Universal.Light2D>(true))
            if (light.lightType == UnityEngine.Rendering.Universal.Light2D.LightType.Global && WorldManager.Instance != null)
                light.gameObject.SetActive(false);
    }

    private void OnEnable() => Current = this;

    private void OnDisable()
    {
        if (Current == this) Current = null;
    }

    public RoomDoor FindDoor(string doorId)
    {
        foreach (RoomDoor d in GetComponentsInChildren<RoomDoor>())
            if (d.DoorId == doorId) return d;
        return null;
    }

    public Hearth FindHearth(string hearthId)
    {
        foreach (Hearth h in GetComponentsInChildren<Hearth>())
            if (h.HearthId == hearthId) return h;
        return null;
    }
}
