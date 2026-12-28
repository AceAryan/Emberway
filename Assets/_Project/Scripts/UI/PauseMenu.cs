using UnityEngine;
using UnityEngine.SceneManagement;

// Phase 8: Esc / Start while playing. Resume, Map, Settings, Quit to title (saves first), Quit game.
// Dev mode (DevMode.Enabled) adds Dev: Cutscenes (replay any cutscene) and Dev: Teleport (any room, on the map).
// Runs with Time.timeScale = 0; menus and fades use unscaled time.
public class PauseMenu : MonoBehaviour
{
    public const string TitleScene = "Title";

    public static bool IsOpen => _instance != null;
    private static PauseMenu _instance;

    private MenuList _list;
    private RectTransform _main;
    private SettingsPanel _settings;
    private float _prevTimeScale;
    private int _openedFrame;
    private bool _confirmQuit;
    private RectTransform _dev;
    private MenuList _devList;

    public static bool CanOpen =>
        _instance == null && !HearthMenu.IsOpen && !MapScreen.IsOpen && !CutscenePlayer.IsPlaying && !DialogueBox.IsPlaying
        && !Finale.Running
        && (WorldManager.Instance == null || !WorldManager.Instance.IsBusy);

    public static void Open()
    {
        if (!CanOpen) return;
        var go = new GameObject("PauseMenu");
        _instance = go.AddComponent<PauseMenu>();
        _instance.Build();
    }

    private void Build()
    {
        _prevTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        _openedFrame = Time.frameCount;
        Sfx.UI("menu_open", 0.7f);
        UIKit.MakeCanvas(gameObject, 960);
        UIKit.Box(UIKit.Stretch(transform, "Dim"), UIKit.Dim);
        bool dev = DevMode.Enabled;
        _main = UIKit.Rect(transform, "Main", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, dev ? 740f : 600f));
        UIKit.Frame(_main);
        UIKit.Label(UIKit.Rect(_main, "Title", new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(560f, 70f)),
                    "Paused", 52, UIKit.Ember, TextAnchor.MiddleCenter, FontStyle.Bold);
        GameSession session = GameSession.Instance;
        string where = Room.Current != null ? WorldAtlas.RegionOf(Room.Current.RoomId) : "";
        string time = session != null ? SlotSummary.FormatTime(session.Data.PlayTime) : "";
        UIKit.Label(UIKit.Rect(_main, "Where", new Vector2(0.5f, 1f), new Vector2(0f, -105f), new Vector2(560f, 36f)),
                    where.Length > 0 ? $"{where}   ·   {time}" : time, 24, UIKit.Muted, TextAnchor.MiddleCenter, FontStyle.Italic);
        _list = new MenuList(_main, new Vector2(0.5f, 1f), new Vector2(0f, -150f), 560f, 66f, 38);
        _list.Add("Resume", Close);
        _list.Add("Map", () => { Close(false); MapScreen.OpenView(); }, enabled: () => MapScreen.Available);
        _list.Add("Settings", () => { _main.gameObject.SetActive(false); _settings.Open(); });
        if (dev)
        {
            _list.Add("Dev: Cutscenes", OpenDevCutscenes);
            _list.Add("Dev: Teleport", DevTeleport, enabled: () => MapScreen.Available && WorldManager.Instance != null);
        }
        _list.Add("Quit to title", () => AskQuit(), value: () => _confirmQuit ? "(confirm)" : null);
        _list.Add("Quit game", QuitGame);
        _list.Refresh();
        _settings = new SettingsPanel(transform);
    }

    private void OpenDevCutscenes()
    {
        if (_dev == null)
        {
            string[] ids = DevMode.CutsceneIds();
            _dev = UIKit.Rect(transform, "DevCutscenes", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 200f + (ids.Length + 1) * 60f));
            UIKit.Frame(_dev);
            UIKit.Label(UIKit.Rect(_dev, "Title", new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(560f, 70f)),
                        "Cutscenes", 48, UIKit.Ember, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Label(UIKit.Rect(_dev, "Hint", new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(560f, 32f)),
                        "dev mode: plays without marking it seen", 22, UIKit.Muted, TextAnchor.MiddleCenter, FontStyle.Italic);
            _devList = new MenuList(_dev, new Vector2(0.5f, 1f), new Vector2(0f, -135f), 520f, 60f, 34);
            foreach (string id in ids)
            {
                string pick = id;
                _devList.Add(id.Replace('_', ' '), () => PlayCutscene(pick));
            }
            _devList.Add("Back", CloseDev);
            _devList.Refresh();
        }
        _dev.gameObject.SetActive(true);
        _main.gameObject.SetActive(false);
        _openedFrame = Time.frameCount;
    }

    private void CloseDev()
    {
        Sfx.UI("menu_back", 0.6f);
        _dev.gameObject.SetActive(false);
        _main.gameObject.SetActive(true);
        _openedFrame = Time.frameCount;
    }

    private void PlayCutscene(string id)
    {
        Close(false);
        if (!CutscenePlayer.Play(id)) Notice.Show("Couldn't play cutscene " + id, NoticeStyle.Hint, 2f);
    }

    private void DevTeleport()
    {
        Close(false);
        WorldManager.Instance.OfferDevTeleport();
    }

    private void AskQuit()
    {
        if (!_confirmQuit) { _confirmQuit = true; Notice.Show("Progress is kept up to your last hearth; sparks and items are saved now.", NoticeStyle.Hint, 3f); return; }
        QuitToTitle();
    }

    public static void QuitToTitle()
    {
        GameSession.Instance?.Save();
        Time.timeScale = 1f;
        if (_instance != null) Destroy(_instance.gameObject);
        _instance = null;
        if (Application.CanStreamedLevelBeLoaded(TitleScene)) SceneManager.LoadScene(TitleScene);
        else Debug.LogError("[PauseMenu] The Title scene isn't in the build list. Run Emberway > Setup > Phase 8 Presentation.");
    }

    private static void QuitGame()
    {
        GameSession.Instance?.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Update()
    {
        if (Time.frameCount == _openedFrame) return;
        if (_settings.IsOpen)
        {
            if (!_settings.Tick()) { _main.gameObject.SetActive(true); _openedFrame = Time.frameCount; }
            return;
        }
        if (_dev != null && _dev.gameObject.activeSelf)
        {
            if (MenuInput.Back()) { CloseDev(); return; }
            _devList.Tick();
            return;
        }
        if (Application.isEditor == false && !Debug.isDebugBuild && UnityEngine.InputSystem.Keyboard.current != null
            && UnityEngine.InputSystem.Keyboard.current.f10Key.wasPressedThisFrame)
        {
            bool on = DevMode.Toggle();
            Notice.Show(on ? "Dev mode on (reopen the menu)" : "Dev mode off", NoticeStyle.Hint, 2f);
            Close();
            return;
        }
        if (MenuInput.Back()) { Close(); return; }
        int before = _list.Index;
        _list.Tick();
        if (_list.Index != before && _confirmQuit) { _confirmQuit = false; _list.Refresh(); }
    }

    private void Close() => Close(true);

    private void Close(bool sound)
    {
        if (sound) Sfx.UI("menu_back", 0.6f);
        Time.timeScale = _prevTimeScale <= 0f ? 1f : _prevTimeScale;
        _instance = null;
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
            Time.timeScale = 1f;
            }
    }
}
