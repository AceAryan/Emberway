using UnityEngine;
using UnityEngine.UI;

// Shows the player's health as hearts (one per max HP), top-left of the screen.
//   full heart        = health
//   ember-outlined    = recoverable (lost to an imperfect parry; land hits to win it back)
//   empty heart       = lost
// Listens to PlayerHealthChangedEvent, so it never references the player directly.
[RequireComponent(typeof(RectTransform))]
public class HealthHUD : MonoBehaviour
{
    [SerializeField] private Sprite _fullHeart;
    [SerializeField] private Sprite _emptyHeart;
    [SerializeField] private Sprite _recoverableHeart;
    [Tooltip("Heart size in canvas units. Canvas reference is 640x360 and the art is 13x12 px, so 26 = 2x pixels.")]
    [SerializeField] private float _heartSize = 26f;
    [SerializeField] private float _spacing = 3f;
    [Tooltip("A heart that is lost or regained briefly pops to this scale.")]
    [SerializeField] private float _lostPopScale = 1.5f;
    [SerializeField] private float _lostPopTime = 0.2f;

    private IconRow _row;
    private int _shownCurrent = -1;
    // 5.6 Polish: the row shakes when hit, the screen edge flashes red, and on the last heart it beats
    private float _shake, _hurtFlash;
    private int _current, _max;
    private Vector2 _home;
    private Image _vignette;

    private void Awake()
    {
        _row = new IconRow((RectTransform)transform, "Heart", _heartSize, _heartSize * 12f / 13f, _spacing);
        _home = ((RectTransform)transform).anchoredPosition;
    }

    private void Start()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        var rt = new GameObject("Danger Vignette", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(canvas.transform, false);
        rt.SetAsFirstSibling();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        _vignette = rt.gameObject.AddComponent<Image>();
        _vignette.sprite = VignetteSprite();
        _vignette.color = new Color(0.75f, 0.08f, 0.1f, 0f);
        _vignette.raycastTarget = false;
    }

    private void OnEnable() => EventBus<PlayerHealthChangedEvent>.Subscribe(OnHealthChanged);
    private void OnDisable() => EventBus<PlayerHealthChangedEvent>.Unsubscribe(OnHealthChanged);

    private void OnHealthChanged(PlayerHealthChangedEvent e)
    {
        _row.EnsureCount(e.Max);

        for (int i = 0; i < e.Max; i++)
        {
            bool full = i < e.Current;
            bool recoverable = !full && i < e.Current + e.Recoverable && _recoverableHeart != null;
            _row.SetSprite(i, full ? _fullHeart : recoverable ? _recoverableHeart : _emptyHeart);

            bool changed = _shownCurrent >= 0 && full != (i < _shownCurrent);   // lost or regained just now
            if (changed) _row.Pop(i, _lostPopTime);
        }
        if (_shownCurrent >= 0 && e.Current < _shownCurrent) { _shake = 0.3f; _hurtFlash = 0.5f; }
        _shownCurrent = e.Current;
        _current = e.Current;
        _max = e.Max;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        _row.Tick(dt, _lostPopScale, _lostPopTime);

        _shake = Mathf.Max(0f, _shake - dt);
        var rt = (RectTransform)transform;
        rt.anchoredPosition = _home + (_shake > 0f ? Random.insideUnitCircle * (6f * _shake) : Vector2.zero);

        // last heart: a heartbeat (two quick beats a second) on the heart and the screen edge
        bool danger = _current == 1 && _max > 1;
        float beat = 0f;
        if (danger)
        {
            float p = Mathf.Repeat(Time.unscaledTime * 1.1f, 1f);
            beat = Mathf.Max(Mathf.Exp(-p * 18f), 0.7f * Mathf.Exp(-Mathf.Max(0f, p - 0.2f) * 18f) * (p > 0.2f ? 1f : 0f));
            if (_row.Count > 0) _row.SetScale(0, 1f + 0.22f * beat);
        }
        _hurtFlash = Mathf.Max(0f, _hurtFlash - dt * 1.6f);
        if (_vignette != null)
        {
            float a = Mathf.Max(_hurtFlash, danger ? 0.18f + 0.3f * beat : 0f);
            _vignette.color = new Color(0.75f, 0.08f, 0.1f, a);
            _vignette.enabled = a > 0.01f && !CutscenePlayer.IsPlaying;
        }
    }

    private static Sprite _vignetteSprite;

    // A soft edge-only gradient (transparent middle), built once.
    private static Sprite VignetteSprite()
    {
        if (_vignetteSprite != null) return _vignetteSprite;
        const int w = 160, h = 90;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f) / w * 2f - 1f, dy = (y + 0.5f) / h * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 1.1f);
                float a = Mathf.Clamp01((d - 0.55f) / 0.6f);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return _vignetteSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }
}
