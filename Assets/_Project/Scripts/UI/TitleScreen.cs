using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Phase 8: the title scene (Scenes/Title.unity, first in the build). Continue / Play (3 save slots) / Settings / Quit.
// Picking a slot tells GameSession which file to use, then loads the Core scene, which boots the world as before.
public class TitleScreen : MonoBehaviour
{
    public const string CoreScene = "Core";

    [Tooltip("The game's input actions: the Controls screen rebinds them (the same asset the player uses).")]
    [SerializeField] private InputActionAsset _actions;
    [SerializeField] private Sprite _background;

    private enum Screen { Main, Slots, SlotActions }

    private Screen _screen;
    private MenuList _main, _slots, _slotActions;
    private RectTransform _mainPanel, _slotPanel, _actionPanel, _logo;
    private Text _actionTitle;
    private SettingsPanel _settings;
    private Image _fade;
    private int _slot;
    private bool _confirm, _leaving;
    private readonly SaveData[] _saves = new SaveData[SlotSummary.Slots];

    private void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        // HUDs from a previous run survive scene loads: the title is not the place for them.
        foreach (MonoBehaviour hud in new MonoBehaviour[] { FindFirstObjectByType<GuardHUD>(), FindFirstObjectByType<SparksHUD>(),
                                                             FindFirstObjectByType<BossHUD>(), FindFirstObjectByType<NoticeHUD>() })
            if (hud != null) Destroy(hud.gameObject);
    }

    // Phase 10: set before returning to the title to continue the last slot at once (New Game+ reload).
    public static bool AutoContinue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAutoContinue() => AutoContinue = false;

    private void Start()
    {
        if (AutoContinue)
        {
            AutoContinue = false;
            Settings.UseActions(_actions);
            Settings.Apply();
            AudioManager.Ensure();
            GameSession.StartSlot(GameSession.LastSlot, false);
            SceneManager.LoadScene(CoreScene);
            return;
        }
        Settings.UseActions(_actions);
        Settings.Apply();
        AudioManager.Ensure();
        AudioManager.Instance.SetAmbience("");
        AudioManager.Instance.SetMusic("mus_title", 1f);
        Build();
        StartCoroutine(FadeIn());
    }

    private void Build()
    {
        UIKit.MakeCanvas(gameObject, 100);
        Image bg = UIKit.Box(UIKit.Stretch(transform, "Background"), _background != null ? Color.white : new Color(0.06f, 0.05f, 0.08f));
        if (_background != null) { bg.sprite = _background; bg.preserveAspect = false; }
        UIKit.Box(UIKit.Stretch(transform, "Shade"), new Color(0.03f, 0.02f, 0.05f, 0.55f));

        _logo = UIKit.Rect(transform, "Logo", new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(1400f, 200f));
        UIKit.Label(_logo, "EMBERWAY", 150, UIKit.Ember, TextAnchor.MiddleCenter, FontStyle.Bold);
        // 5.6 Polish: a thick ink outline around the logo (pixel-style) and an ornamental rule under it
        Outline ink = _logo.GetComponent<Text>().gameObject.AddComponent<Outline>();
        ink.effectColor = UIKit.Ink;
        ink.effectDistance = new Vector2(6f, -6f);
        UIKit.Divider(UIKit.Rect(_logo, "Rule", new Vector2(0.5f, 0f), new Vector2(0f, -150f), new Vector2(384f, 20f)));   // under the subtitle
        UIKit.Label(UIKit.Rect(transform, "Sub", new Vector2(0.5f, 1f), new Vector2(0f, -305f), new Vector2(1400f, 50f)),
                    "the long way home", 36, UIKit.Paper, TextAnchor.MiddleCenter, FontStyle.Italic);

        _mainPanel = UIKit.Rect(transform, "Main", new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(600f, 400f));
        _main = new MenuList(_mainPanel, new Vector2(0.5f, 1f), Vector2.zero, 600f, 70f, 42);
        _main.Add("Continue", Continue, enabled: () => _saves[GameSession.LastSlot] != null);
        _main.Add("Play", () => Show(Screen.Slots));
        _main.Add("Settings", () => { _mainPanel.gameObject.SetActive(false); _logo.gameObject.SetActive(false); _settings.Open(); });
        _main.Add("Quit", Quit);

        _slotPanel = UIKit.Rect(transform, "Slots", new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(1300f, 520f));
        UIKit.Frame(_slotPanel);
        UIKit.Label(UIKit.Rect(_slotPanel, "Title", new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(1200f, 60f)),
                    "Choose a journey", 42, UIKit.Ember, TextAnchor.MiddleCenter, FontStyle.Bold);
        _slots = new MenuList(_slotPanel, new Vector2(0.5f, 1f), new Vector2(0f, -90f), 1200f, 130f, 34);

        _actionPanel = UIKit.Rect(transform, "SlotActions", new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(700f, 420f));
        UIKit.Frame(_actionPanel);
        _actionTitle = UIKit.Label(UIKit.Rect(_actionPanel, "Title", new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(640f, 60f)),
                                   "", 40, UIKit.Ember, TextAnchor.MiddleCenter, FontStyle.Bold);
        _slotActions = new MenuList(_actionPanel, new Vector2(0.5f, 1f), new Vector2(0f, -100f), 640f, 66f, 36);
        _slotActions.Add("Continue", () => Begin(_slot, false));
        _slotActions.Add("Start over", () => Confirm(() => Begin(_slot, true)), () => _confirm && _slotActions.Index == 1 ? "(confirm)" : null);
        _slotActions.Add("Delete", () => Confirm(DeleteSlot), () => _confirm && _slotActions.Index == 2 ? "(confirm)" : null);
        _slotActions.Add("Back", () => Show(Screen.Slots));

        _settings = new SettingsPanel(transform);
        _fade = UIKit.Box(UIKit.Stretch(transform, "Fade"), Color.black);

        ReadSlots();
        Show(Screen.Main);
        if (_saves[GameSession.LastSlot] == null) _main.Index = 1;
        _main.Refresh();
    }

    private void ReadSlots()
    {
        SaveStore store = GameSession.Store;
        for (int i = 0; i < SlotSummary.Slots; i++) _saves[i] = store.Exists(i) ? store.Read(i) : null;
        _slots.Clear();
        for (int i = 0; i < SlotSummary.Slots; i++)
        {
            int slot = i;
            MenuList.Item item = _slots.Add($"Slot {i + 1}", () => PickSlot(slot));
            item.Label = $"Slot {i + 1}:  {SlotSummary.Title(_saves[i])}\n<size=26><color=#8d8f98>{SlotSummary.Detail(_saves[i])}</color></size>";
            item.Text.supportRichText = true;
        }
        _slots.Refresh();
    }

    private void Show(Screen screen)
    {
        _screen = screen;
        _confirm = false;
        _mainPanel.gameObject.SetActive(screen == Screen.Main);
        _logo.gameObject.SetActive(screen != Screen.SlotActions);
        _slotPanel.gameObject.SetActive(screen == Screen.Slots);
        _actionPanel.gameObject.SetActive(screen == Screen.SlotActions);
        if (screen == Screen.SlotActions) { _slotActions.Index = 0; _actionTitle.text = $"Slot {_slot + 1}"; }
        _main.Refresh(); _slots.Refresh(); _slotActions.Refresh();
    }

    private void PickSlot(int slot)
    {
        _slot = slot;
        if (_saves[slot] == null) Begin(slot, true);
        else Show(Screen.SlotActions);
    }

    private void Confirm(System.Action action)
    {
        if (!_confirm) { _confirm = true; _slotActions.Refresh(); return; }
        _confirm = false;
        action();
    }

    private void DeleteSlot()
    {
        GameSession.Store.Delete(_slot);
        Sfx.UI("fizzle", 0.7f);
        ReadSlots();
        Show(Screen.Slots);
    }

    private void Continue() => Begin(GameSession.LastSlot, false);

    private void Begin(int slot, bool newGame)
    {
        if (_leaving) return;
        _leaving = true;
        GameSession.StartSlot(slot, newGame);
        StartCoroutine(Leave());
    }

    private IEnumerator Leave()
    {
        AudioManager.Instance?.SetMusic("", 1f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.8f)
        {
            _fade.color = new Color(0f, 0f, 0f, t);
            yield return null;
        }
        SceneManager.LoadScene(CoreScene);
    }

    private IEnumerator FadeIn()
    {
        for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 1.2f)
        {
            _fade.color = new Color(0f, 0f, 0f, t);
            yield return null;
        }
        _fade.color = Color.clear;
        _fade.raycastTarget = false;
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Update()
    {
        if (_leaving) return;
        float glow = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 1.6f);
        _logo.localScale = Vector3.one * (0.99f + 0.01f * glow);
        if (_settings.IsOpen)
        {
            if (!_settings.Tick()) { _mainPanel.gameObject.SetActive(true); _logo.gameObject.SetActive(true); }
            return;
        }
        switch (_screen)
        {
            case Screen.Main: _main.Tick(); break;
            case Screen.Slots:
                if (MenuInput.Back()) { Sfx.UI("menu_back", 0.6f); Show(Screen.Main); }
                else _slots.Tick();
                break;
            case Screen.SlotActions:
                if (MenuInput.Back()) { Sfx.UI("menu_back", 0.6f); Show(Screen.Slots); }
                else
                {
                    int before = _slotActions.Index;
                    _slotActions.Tick();
                    if (_slotActions.Index != before) { _confirm = false; _slotActions.Refresh(); }
                }
                break;
        }
    }
}
