using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Phase 8: the world map (Map: Tab / M / Select, or from the pause menu) and hearth fast travel.
//   View    rooms Mira has visited, coloured by region; where she is; lit hearths; bosses still waiting.
//   Travel  opened from a hearth: pick another lit hearth (left/right), confirm to go, back to stay.
//   Dev     dev mode teleport: the whole map; left/right pick any room (up/down jump 5), confirm to go.
public class MapScreen : MonoBehaviour
{
    public static bool IsOpen => _instance != null;
    private static MapScreen _instance;

    public static bool Available => WorldMapData.Instance != null && GameSession.Instance != null;

    private enum Mode { View, Travel, Dev }

    private Mode _mode;
    private Action<WorldMapData.RoomEntry> _onPick;
    private Action _onCancel;
    private float _prevTimeScale;
    private int _openedFrame;
    private RectTransform _area;
    private readonly List<WorldMapData.RoomEntry> _hearths = new List<WorldMapData.RoomEntry>();
    private readonly List<Image> _hearthIcons = new List<Image>();
    private readonly Dictionary<string, Image> _roomFrames = new Dictionary<string, Image>();
    private int _cursor;
    private Text _caption;
    private Image _player;
    private Vector2 _origin;
    private float _scale;

    private static readonly Dictionary<string, Color> BiomeColors = new Dictionary<string, Color>
    {
        ["forest"] = new Color32(0x4e, 0x7a, 0x4a, 0xff),
        ["gloom"] = new Color32(0x4f, 0x4a, 0x8a, 0xff),
        ["cinder"] = new Color32(0x9a, 0x4a, 0x2e, 0xff),
        ["gateway"] = new Color32(0xb8, 0xb4, 0xc8, 0xff),
    };

    public static void OpenView()
    {
        if (_instance != null || !Available) return;
        Create(Mode.View, null, null, null);
    }

    // Returns false (and shows nothing) if there's no other lit hearth to go to.
    public static bool OpenTravel(string fromHearth, Action<WorldMapData.RoomEntry> onPick, Action onCancel)
    {
        if (_instance != null || !Available) return false;
        int lit = 0;
        foreach (WorldMapData.RoomEntry r in WorldMapData.Instance.Rooms)
            if (r.HearthId.Length > 0 && GameSession.Instance.Data.IsHearthLit(r.HearthId) && r.HearthId != fromHearth) lit++;
        if (lit == 0) return false;
        Create(Mode.Travel, fromHearth, onPick, onCancel);
        return true;
    }

    public static bool OpenDevTeleport(Action<WorldMapData.RoomEntry> onPick, Action onCancel)
    {
        if (_instance != null || !Available || WorldMapData.Instance.Rooms.Count == 0) return false;
        Create(Mode.Dev, null, onPick, onCancel);
        return true;
    }

    private static void Create(Mode mode, string fromHearth, Action<WorldMapData.RoomEntry> onPick, Action onCancel)
    {
        var go = new GameObject("MapScreen");
        _instance = go.AddComponent<MapScreen>();
        _instance._mode = mode;
        _instance._onPick = onPick;
        _instance._onCancel = onCancel;
        _instance.Build(fromHearth);
    }

    private void Build(string fromHearth)
    {
        _prevTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        _openedFrame = Time.frameCount;
        Sfx.UI("menu_open", 0.7f);
        UIKit.MakeCanvas(gameObject, 970);
        UIKit.Box(UIKit.Stretch(transform, "Back"), new Color(0.05f, 0.04f, 0.06f, 0.96f));
        UIKit.Label(UIKit.Rect(transform, "Title", new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1200f, 70f)),
                    _mode == Mode.Travel ? "Travel to a hearth" : _mode == Mode.Dev ? "Dev: teleport anywhere" : "Map", 50, UIKit.Ember, TextAnchor.MiddleCenter, FontStyle.Bold);
        _caption = UIKit.Label(UIKit.Rect(transform, "Caption", new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1600f, 44f)),
                               "", 28, UIKit.Paper);
        _area = UIKit.Rect(transform, "Area", new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1760f, 820f));

        WorldMapData map = WorldMapData.Instance;
        SaveData data = GameSession.Instance.Data;
        string here = Room.Current != null ? Room.Current.RoomId : data.HearthRoom;
        var shown = new List<WorldMapData.RoomEntry>();
        foreach (WorldMapData.RoomEntry r in map.Rooms)
            if (_mode == Mode.Dev || data.VisitedRooms.Contains(r.Room) || r.Room == here) shown.Add(r);
        if (shown.Count == 0) shown.AddRange(map.Rooms.FindAll(r => r.Room == here));

        // Fit the visited part of the world into the area.
        RectInt bounds = shown.Count > 0 ? shown[0].Rect : new RectInt(0, 0, 10, 10);
        foreach (WorldMapData.RoomEntry r in shown)
        {
            int xMin = Mathf.Min(bounds.xMin, r.Rect.xMin), yMin = Mathf.Min(bounds.yMin, r.Rect.yMin);
            int xMax = Mathf.Max(bounds.xMax, r.Rect.xMax), yMax = Mathf.Max(bounds.yMax, r.Rect.yMax);
            bounds = new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);
        }
        _scale = Mathf.Clamp(Mathf.Min(1700f / Mathf.Max(1, bounds.width), 760f / Mathf.Max(1, bounds.height)), 2f, 14f);
        _origin = new Vector2(bounds.center.x, bounds.center.y);

        foreach (WorldMapData.RoomEntry r in shown) DrawRoom(r, r.Room == here, data);
        DrawRegionLabels(shown);

        if (_mode == Mode.Dev)
        {
            _hearths.AddRange(shown);
            _hearths.Sort((a, b) => a.Rect.x != b.Rect.x ? a.Rect.x.CompareTo(b.Rect.x) : a.Rect.y.CompareTo(b.Rect.y));
            _cursor = Mathf.Max(0, _hearths.FindIndex(r => r.Room == here));
        }
        else if (_mode == Mode.Travel)
        {
            foreach (WorldMapData.RoomEntry r in map.Rooms)
                if (r.HearthId.Length > 0 && data.IsHearthLit(r.HearthId) && r.HearthId != fromHearth) _hearths.Add(r);
            _hearths.Sort((a, b) => a.Rect.x.CompareTo(b.Rect.x));
            // start on the nearest hearth to the right of where we are
            WorldMapData.RoomEntry from = map.FindHearth(fromHearth);
            _cursor = 0;
            if (from != null)
                for (int i = 0; i < _hearths.Count; i++) if (_hearths[i].Rect.x > from.Rect.x) { _cursor = i; break; }
        }

        // Mira's marker
        Room room = Room.Current;
        WorldMapData.RoomEntry cur = map.Find(here);
        if (cur != null)
        {
            Vector2 local = new Vector2(cur.Rect.width * 0.5f, cur.Rect.height * 0.3f);
            PlayerController p = FindFirstObjectByType<PlayerController>();
            if (room != null && p != null)
            {
                Rect a = room.Area;
                local = new Vector2(p.transform.position.x - a.xMin, p.transform.position.y - a.yMin);
            }
            _player = Marker("Mira", ToMap(cur.Rect.x + local.x, cur.Rect.y + local.y), 18f, UIKit.Ember);
        }
        UpdateCaption();
    }

    private Vector2 ToMap(float x, float y) => new Vector2((x - _origin.x) * _scale, (y - _origin.y) * _scale);

    private void DrawRoom(WorldMapData.RoomEntry r, bool here, SaveData data)
    {
        Color c = BiomeColors.TryGetValue(r.Biome, out Color bc) ? bc : BiomeColors["forest"];
        Vector2 center = ToMap(r.Rect.center.x, r.Rect.center.y);
        var size = new Vector2(r.Rect.width * _scale, r.Rect.height * _scale);
        RectTransform frame = UIKit.Rect(_area, r.Room, new Vector2(0.5f, 0.5f), center, size + new Vector2(4f, 4f));
        _roomFrames[r.Room] = UIKit.Box(frame, here ? UIKit.Gold : new Color(0f, 0f, 0f, 0.8f));
        RectTransform fill = UIKit.Rect(frame, "Fill", new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(2f, 2f));
        UIKit.Box(fill, c);
        if (r.HearthId.Length > 0)
        {
            bool lit = data.IsHearthLit(r.HearthId);
            Image icon = Marker("Hearth " + r.Room, ToMap(r.Rect.x + r.HearthCell.x + 0.5f, r.Rect.y + r.HearthCell.y + 0.5f), 16f,
                                lit ? UIKit.Gold : UIKit.Muted);
            if (lit) _hearthIcons.Add(icon);
        }
        if (r.Boss.Length > 0 && !data.HasFlag(WorldFlags.BossDefeated(r.Boss)))
            Marker("Boss " + r.Room, center, 20f, new Color(0.85f, 0.15f, 0.15f));
    }

    private void DrawRegionLabels(List<WorldMapData.RoomEntry> shown)
    {
        var groups = new Dictionary<string, (Vector2 sum, int n, float top)>();
        foreach (WorldMapData.RoomEntry r in shown)
        {
            string region = WorldAtlas.RegionOf(r.Room);
            groups.TryGetValue(region, out var g);
            groups[region] = (g.sum + new Vector2(r.Rect.center.x, r.Rect.center.y), g.n + 1, Mathf.Max(g.top, r.Rect.yMax));
        }
        foreach (var kv in groups)
        {
            Vector2 c = kv.Value.sum / kv.Value.n;
            UIKit.Label(UIKit.Rect(_area, "Region " + kv.Key, new Vector2(0.5f, 0.5f), ToMap(c.x, kv.Value.top) + new Vector2(0f, 26f), new Vector2(500f, 40f)),
                        kv.Key, 26, UIKit.Paper, TextAnchor.MiddleCenter, FontStyle.Italic);
        }
    }

    private Image Marker(string name, Vector2 pos, float size, Color color)
    {
        RectTransform rt = UIKit.Rect(_area, name, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
        rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image img = UIKit.Box(rt, color);
        return img;
    }

    private void UpdateCaption()
    {
        if (_mode == Mode.View)
        {
            _caption.text = "Back / Map to close";
            return;
        }
        WorldMapData.RoomEntry h = _hearths[_cursor];
        _caption.text = _mode == Mode.Dev
            ? $"<  {WorldAtlas.RegionOf(h.Room)}: {h.Room.Replace('_', ' ')}  >   ({_cursor + 1}/{_hearths.Count})      Confirm to teleport   ·   Back to stay"
            : $"<  {WorldAtlas.RegionOf(h.Room)}: {h.Room.Replace('_', ' ')}  >      Confirm to travel   ·   Back to stay";
    }

    private void Update()
    {
        Time.timeScale = 0f;   // the hearth menu closing behind us resets it
        float blink = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
        if (_player != null) _player.color = Color.Lerp(UIKit.Ember, UIKit.Paper, blink);
        if (Time.frameCount == _openedFrame) return;

        if (_mode == Mode.Travel || _mode == Mode.Dev)
        {
            Vector2Int m = MenuInput.Move();
            int step = m.x != 0 ? m.x : -m.y * (_mode == Mode.Dev ? 5 : 1);
            if (step != 0)
            {
                _cursor = ((_cursor + step) % _hearths.Count + _hearths.Count) % _hearths.Count;
                Sfx.UI("menu_move", 0.5f);
                UpdateCaption();
            }
            if (_mode == Mode.Dev) HighlightRoom(blink); else HighlightHearth(blink);
            if (MenuInput.Confirm())
            {
                Sfx.UI("menu_select", 0.7f);
                WorldMapData.RoomEntry pick = _hearths[_cursor];
                Close(false);
                _onPick?.Invoke(pick);
            }
            else if (MenuInput.Back())
            {
                Close(true);
                _onCancel?.Invoke();
            }
            return;
        }
        if (MenuInput.Back() || MapPressed()) Close(true);
    }

    private void HighlightRoom(float blink)
    {
        string pick = _hearths[_cursor].Room;
        foreach (var kv in _roomFrames)
            kv.Value.color = kv.Key == pick ? Color.Lerp(UIKit.Gold, Color.white, blink) : new Color(0f, 0f, 0f, 0.8f);
    }

    private void HighlightHearth(float blink)
    {
        WorldMapData.RoomEntry h = _hearths[_cursor];
        foreach (Image icon in _hearthIcons)
        {
            bool on = icon.name == "Hearth " + h.Room;
            icon.color = on ? Color.Lerp(UIKit.Gold, Color.white, blink) : UIKit.Gold;
            icon.rectTransform.sizeDelta = Vector2.one * (on ? 26f : 16f);
        }
    }

    private static bool MapPressed()
    {
        var k = UnityEngine.InputSystem.Keyboard.current;
        var g = UnityEngine.InputSystem.Gamepad.current;
        return (k != null && (k.tabKey.wasPressedThisFrame || k.mKey.wasPressedThisFrame)) || (g != null && g.selectButton.wasPressedThisFrame);
    }

    private void Close(bool sound)
    {
        if (sound) Sfx.UI("menu_back", 0.6f);
        Time.timeScale = _prevTimeScale <= 0f ? 1f : _prevTimeScale;
        _instance = null;
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (_instance == this) { _instance = null; Time.timeScale = 1f; }
    }
}
