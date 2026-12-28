using UnityEngine;
using UnityEngine.UI;

// Boss bar along the bottom of the screen (Phase 7) and the big title card when a fight starts.
// Health shows a lagging "chip" trail so big hits read clearly; single bosses also show posture.
public class BossHUD : MonoBehaviour
{
    private static BossHUD _instance;

    private BossArena _arena;
    private CanvasGroup _barGroup, _titleGroup;
    private Text _name, _title, _subtitle;
    private Image _health, _chip, _posture;
    private GameObject _postureRow;
    private float _chipValue = 1f, _chipDelay;
    private float _lastHealth = 1f;
    private float _titleTime = -1f;
    private float _hideAt = -1f;

    private static readonly Color HealthColor = new Color32(0xd9, 0x42, 0x3a, 0xff);
    private static readonly Color ChipColor = new Color32(0xff, 0xf4, 0xc2, 0xff);
    private static readonly Color PostureColor = new Color32(0xff, 0xd8, 0x7a, 0xff);

    public static void Show(BossArena arena)
    {
        Ensure();
        _instance.Begin(arena);
    }

    public static void Defeated()
    {
        if (_instance == null) return;
        _instance._name.text = _instance._arena != null && _instance._arena.Def != null
            ? _instance._arena.Def.Title + " - defeated" : "Defeated";
        _instance._hideAt = Time.unscaledTime + 2.5f;
    }

    private static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("BossHUD");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<BossHUD>();
    }

    private void Awake()
    {
        UIKit.MakeCanvas(gameObject, 25);

        RectTransform bar = UIKit.Rect(transform, "Bar", new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1100f, 90f));
        _barGroup = bar.gameObject.AddComponent<CanvasGroup>();
        _name = UIKit.Label(UIKit.Rect(bar, "Name", new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(1100f, 36f)),
                            "", 30, UIKit.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
        RectTransform back = UIKit.Rect(bar, "Back", new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(1100f, 22f));
        UIKit.Box(back, UIKit.Ink);
        _chip = Fill(back, "Chip", ChipColor, 18f);
        _health = Fill(back, "Health", HealthColor, 18f);
        RectTransform pBack = UIKit.Rect(bar, "PostureBack", new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(600f, 10f));
        UIKit.Box(pBack, UIKit.Ink);
        _posture = Fill(pBack, "Posture", PostureColor, 6f);
        _postureRow = pBack.gameObject;

        RectTransform card = UIKit.Rect(transform, "Title", new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(1600f, 220f));
        _titleGroup = card.gameObject.AddComponent<CanvasGroup>();
        _title = UIKit.Label(UIKit.Rect(card, "Name", new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1600f, 110f)),
                             "", 84, UIKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        _subtitle = UIKit.Label(UIKit.Rect(card, "Sub", new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(1600f, 50f)),
                                "", 34, UIKit.Paper, TextAnchor.MiddleCenter, FontStyle.Italic);
        _barGroup.alpha = 0f;
        _titleGroup.alpha = 0f;
    }

    private static Image Fill(RectTransform parent, string name, Color color, float height)
    {
        RectTransform rt = UIKit.Rect(parent, name, new Vector2(0f, 0.5f), new Vector2(2f, 0f), new Vector2(parent.sizeDelta.x - 4f, height), new Vector2(0f, 0.5f));
        Image img = UIKit.Box(rt, color);
        img.sprite = UIKit.WhiteSprite;
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        return img;
    }

    private void Begin(BossArena arena)
    {
        _arena = arena;
        _hideAt = -1f;
        BossDef def = arena.Def;
        _name.text = def != null ? def.Title : arena.BossId;
        _title.text = def != null ? def.Title.ToUpperInvariant() : "";
        _subtitle.text = def != null ? def.Subtitle : "";
        _chipValue = _lastHealth = 1f;
        _titleTime = 0f;
        _postureRow.SetActive(arena.Main != null);
    }

    private void OnDestroy() { if (_instance == this) _instance = null; }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        bool live = _arena != null && (_hideAt < 0f || Time.unscaledTime < _hideAt) && !CutscenePlayer.IsPlaying;
        if (_arena == null) _titleTime = -1f;
        _barGroup.alpha = Mathf.MoveTowards(_barGroup.alpha, live ? 1f : 0f, dt * 3f);

        // Title card: fade in, hold, fade out (about 3 s).
        if (_titleTime >= 0f)
        {
            _titleTime += dt;
            float a = _titleTime < 0.5f ? _titleTime / 0.5f : _titleTime < 2.6f ? 1f : 1f - (_titleTime - 2.6f) / 0.6f;
            _titleGroup.alpha = Mathf.Clamp01(a);
            if (_titleTime > 3.2f) _titleTime = -1f;
        }
        else _titleGroup.alpha = 0f;

        if (_arena == null) return;
        float hp = _arena.Defeated ? 0f : _arena.HealthFraction;
        if (hp < _lastHealth) _chipDelay = 0.6f;
        _lastHealth = hp;
        _health.fillAmount = hp;
        _chipDelay -= dt;
        if (_chipDelay <= 0f) _chipValue = Mathf.MoveTowards(_chipValue, hp, dt * 0.5f);
        _chipValue = Mathf.Max(_chipValue, hp);
        _chip.fillAmount = _chipValue;

        Enemy main = _arena.Main;
        if (main != null && main.Posture != null && main.Posture.Meter != null)
        {
            PostureMeter m = main.Posture.Meter;
            _posture.fillAmount = m.Normalized;
            _posture.color = m.IsBroken && Mathf.Repeat(Time.unscaledTime * 8f, 1f) < 0.5f ? Color.white : PostureColor;
        }
    }
}
