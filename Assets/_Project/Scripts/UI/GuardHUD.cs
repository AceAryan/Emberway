using UnityEngine;
using UnityEngine.UI;

// Mira's guard bar (Phase 7), under the sparks counter. Hidden while the guard is full and steady;
// fills as imperfect parries wear it down, flashes red on a guard break. Builds itself.
public class GuardHUD : MonoBehaviour
{
    private static GuardHUD _instance;
    private RectTransform _root;
    private Image _fill;
    private CanvasGroup _group;
    private float _target;
    private float _shown;
    private bool _broken;
    private float _visibleUntil;

    private static readonly Color Calm = new Color32(0xff, 0xd8, 0x7a, 0xff);
    private static readonly Color Danger = new Color32(0xe8, 0x4a, 0x3c, 0xff);

    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("GuardHUD");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<GuardHUD>();
    }

    private void Awake()
    {
        UIKit.MakeCanvas(gameObject, 20);
        _root = UIKit.Rect(transform, "Guard", new Vector2(0f, 1f), new Vector2(36f, -250f), new Vector2(240f, 30f));
        _group = _root.gameObject.AddComponent<CanvasGroup>();
        UIKit.Label(UIKit.Rect(_root, "Label", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(80f, 30f)),
                    "GUARD", 18, UIKit.Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
        RectTransform back = UIKit.Rect(_root, "Back", new Vector2(0f, 0.5f), new Vector2(84f, 0f), new Vector2(150f, 12f));
        UIKit.Box(back, UIKit.Ink);
        RectTransform fill = UIKit.Rect(back, "Fill", new Vector2(0f, 0.5f), new Vector2(2f, 0f), new Vector2(146f, 8f));
        _fill = UIKit.Box(fill, Calm);
        _fill.type = Image.Type.Filled;
        _fill.fillMethod = Image.FillMethod.Horizontal;
        _fill.sprite = UIKit.WhiteSprite;
        _group.alpha = 0f;
    }

    private void OnEnable() => EventBus<PlayerGuardChangedEvent>.Subscribe(OnGuard);
    private void OnDisable() => EventBus<PlayerGuardChangedEvent>.Unsubscribe(OnGuard);
    private void OnDestroy() { if (_instance == this) _instance = null; }

    private void OnGuard(PlayerGuardChangedEvent e)
    {
        _target = e.Normalized;
        _broken = e.Broken;
        if (e.Normalized > 0.01f || e.Broken) _visibleUntil = Time.unscaledTime + 1.5f;
    }

    private void Update()
    {
        _shown = Mathf.MoveTowards(_shown, _target, 3f * Time.unscaledDeltaTime);
        _fill.fillAmount = _shown;
        bool flash = _broken && Mathf.Repeat(Time.unscaledTime * 8f, 1f) < 0.5f;
        _fill.color = flash ? Color.white : Color.Lerp(Calm, Danger, _shown * _shown);
        float want = Time.unscaledTime < _visibleUntil && !CutscenePlayer.IsPlaying ? 1f : 0f;
        _group.alpha = Mathf.MoveTowards(_group.alpha, want, 4f * Time.unscaledDeltaTime);
    }
}
