using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Storybook cutscenes: full-screen illustrated stills (Resources/Cutscenes/cut_<image>.png) that drift slowly
// (pan + zoom), letterbox bars, captions typed out at the bottom. Scripts are text files
// (Resources/Cutscenes/<id>.txt, see CutsceneScript).
//
//   CutscenePlayer.Play("prologue", onDone)
//
// The game is paused while it plays (timeScale 0; everything here runs on unscaled time).
//   advance: Space / Enter / E / left click / gamepad A    (first press finishes the typing)
//   skip:    hold Esc / gamepad Start or B
public class CutscenePlayer : MonoBehaviour
{
    private const float FadeTime = 0.6f, TypeSpeed = 45f, SkipHold = 0.7f, Letterbox = 0.1f;

    public static bool IsPlaying { get; private set; }
    private static CutscenePlayer _instance;

    private CanvasGroup _root;
    private RectTransform _frame;
    private Image _picture, _blackout, _skipFill;
    private Text _caption, _more, _skipLabel;
    private bool _skipping;
    private float _skipHeld;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => IsPlaying = false;

    public static bool Play(string id, Action onDone = null)
    {
        if (IsPlaying) return false;
        var asset = Resources.Load<TextAsset>("Cutscenes/" + id);
        if (asset == null)
        {
            Debug.LogWarning($"[Cutscene] No script Resources/Cutscenes/{id}.txt");
            return false;
        }
        CutsceneScript script = CutsceneScript.Parse(asset.text);
        if (!script.IsValid)
        {
            Debug.LogError($"[Cutscene] {id}.txt: " + string.Join("; ", script.Errors));
            return false;
        }
        Ensure();
        _instance.StartCoroutine(_instance.Run(script, onDone));
        return true;
    }

    private static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("CutscenePlayer");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<CutscenePlayer>();
        _instance.Build();
    }

    // ---------------------------------------------------------------- playback

    private IEnumerator Run(CutsceneScript script, Action onDone)
    {
        IsPlaying = true;
        float oldTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        _skipping = false;
        _skipHeld = 0f;
        Sfx.UI("story", 0.9f);

        // fade the game out, then show the first picture from black
        _root.alpha = 0f;
        _picture.enabled = false;
        _caption.text = "";
        yield return Fade(1f, 0.35f);
        _root.alpha = 1f;

        foreach (CutsceneScript.Shot shot in script.Shots)
        {
            if (_skipping) break;
            Sprite sprite = LoadPicture(shot.Image);
            _picture.sprite = sprite;
            _picture.enabled = sprite != null;
            float planned = 0f;
            foreach (string c in shot.Captions) planned += CutsceneScript.ReadingTime(c);
            float shotTime = 0f;
            ApplyFraming(shot, 0f);

            // picture fades in while it starts drifting
            for (float t = 0f; t < FadeTime && !_skipping; t += Time.unscaledDeltaTime)
            {
                shotTime += Time.unscaledDeltaTime;
                ApplyFraming(shot, shotTime / (planned + FadeTime * 2f));
                SetBlackout(1f - t / FadeTime);
                PollSkip();
                yield return null;
            }
            SetBlackout(0f);

            foreach (string caption in shot.Captions)
            {
                if (_skipping) break;
                float read = CutsceneScript.ReadingTime(caption);
                float shown = 0f, typed = 0f;
                bool complete = false;
                _more.enabled = false;
                while (!_skipping)
                {
                    float dt = Time.unscaledDeltaTime;
                    shotTime += dt;
                    shown += dt;
                    ApplyFraming(shot, shotTime / (planned + FadeTime * 2f));
                    PollSkip();
                    if (!complete)
                    {
                        typed += dt * TypeSpeed;
                        int n = Mathf.Min(caption.Length, Mathf.FloorToInt(typed));
                        _caption.text = caption.Substring(0, n);
                        complete = n >= caption.Length;
                        if (AdvancePressed()) { _caption.text = caption; complete = true; }
                        yield return null;
                        continue;
                    }
                    _more.enabled = (Time.unscaledTime % 1f) < 0.6f;
                    if (AdvancePressed() || shown >= read) break;
                    yield return null;
                }
                _more.enabled = false;
            }

            // to black before the next shot
            _caption.text = "";
            for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
            {
                shotTime += Time.unscaledDeltaTime;
                ApplyFraming(shot, shotTime / (planned + FadeTime * 2f));
                SetBlackout(t / FadeTime);
                yield return null;
            }
            SetBlackout(1f);
        }

        // back to the game
        _picture.enabled = false;
        _caption.text = "";
        _more.enabled = false;
        _skipFill.fillAmount = 0f;
        _root.alpha = 0f;
        Time.timeScale = oldTimeScale > 0f ? oldTimeScale : 1f;
        IsPlaying = false;
        SetBlackout(1f);
        _blackout.enabled = true;
        yield return Fade(0f, FadeTime);
        onDone?.Invoke();
    }

    private static Sprite LoadPicture(string image)
    {
        Sprite[] sprites = Resources.LoadAll<Sprite>("Cutscenes/cut_" + image);
        if (sprites.Length == 0) Debug.LogWarning($"[Cutscene] No picture Resources/Cutscenes/cut_{image}.png");
        return sprites.Length > 0 ? sprites[0] : null;
    }

    // Ken Burns: ease between the two framings over the shot.
    private void ApplyFraming(CutsceneScript.Shot shot, float t)
    {
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        float zoom = Mathf.Lerp(shot.From.Zoom, shot.To.Zoom, k);
        float x = Mathf.Lerp(shot.From.X, shot.To.X, k), y = Mathf.Lerp(shot.From.Y, shot.To.Y, k);
        Rect r = _frame.rect;
        _picture.rectTransform.localScale = new Vector3(zoom, zoom, 1f);
        _picture.rectTransform.anchoredPosition = new Vector2(x * r.width, y * r.height);
    }

    private IEnumerator Fade(float target, float time)
    {
        _blackout.enabled = true;
        float start = _blackout.color.a;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            SetBlackout(Mathf.Lerp(start, target, t / time));
            yield return null;
        }
        SetBlackout(target);
    }

    private void SetBlackout(float a)
    {
        _blackout.color = new Color(0f, 0f, 0f, a);
        _blackout.enabled = a > 0.001f;
    }

    // ---------------------------------------------------------------- input

    private static bool AdvancePressed()
    {
        Keyboard k = Keyboard.current;
        Mouse m = Mouse.current;
        Gamepad g = Gamepad.current;
        return (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame))
               || (m != null && m.leftButton.wasPressedThisFrame)
               || (g != null && (g.buttonSouth.wasPressedThisFrame || g.buttonWest.wasPressedThisFrame));
    }

    private void PollSkip()
    {
        Keyboard k = Keyboard.current;
        Gamepad g = Gamepad.current;
        bool held = (k != null && k.escapeKey.isPressed) || (g != null && (g.startButton.isPressed || g.buttonEast.isPressed));
        _skipHeld = held ? _skipHeld + Time.unscaledDeltaTime : 0f;
        _skipFill.fillAmount = Mathf.Clamp01(_skipHeld / SkipHold);
        if (_skipHeld >= SkipHold) _skipping = true;
    }

    // ---------------------------------------------------------------- UI

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1100;   // above the HUD, notices and the room fader
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        RectTransform root = Rect("Root", transform, Vector2.zero, Vector2.one);
        _root = root.gameObject.AddComponent<CanvasGroup>();
        _root.alpha = 0f;
        _root.blocksRaycasts = false;
        Fill(Rect("Background", root, Vector2.zero, Vector2.one), Color.black);

        // the picture: always covers the screen at 16:9, scaled/panned for the drift
        _frame = Rect("Frame", root, Vector2.zero, Vector2.one);
        var fitter = _frame.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 16f / 9f;
        RectTransform pic = Rect("Picture", _frame, Vector2.zero, Vector2.one);
        _picture = pic.gameObject.AddComponent<Image>();
        _picture.raycastTarget = false;
        _picture.enabled = false;

        // letterbox bars + caption on the lower one
        Fill(Rect("Bar Top", root, new Vector2(0f, 1f - Letterbox), Vector2.one), Color.black);
        RectTransform bottom = Rect("Bar Bottom", root, Vector2.zero, new Vector2(1f, Letterbox * 1.6f));
        Fill(bottom, new Color(0f, 0f, 0f, 0.92f));
        _caption = Label(Rect("Caption", bottom, new Vector2(0.12f, 0f), new Vector2(0.88f, 1f)), font, 40, TextAnchor.MiddleCenter);
        _more = Label(Rect("More", bottom, new Vector2(0.9f, 0.1f), new Vector2(0.97f, 0.5f)), font, 30, TextAnchor.MiddleCenter);
        _more.text = "...";
        _more.color = new Color(1f, 0.6f, 0.24f);    // palette EMBER
        _more.enabled = false;

        RectTransform skip = Rect("Skip", root, new Vector2(0.8f, 0.93f), new Vector2(0.98f, 0.99f));
        _skipLabel = Label(skip, font, 22, TextAnchor.MiddleRight);
        _skipLabel.text = "hold ESC to skip";
        _skipLabel.color = new Color(1f, 0.96f, 0.76f, 0.45f);
        RectTransform fillRt = Rect("Fill", skip, new Vector2(0f, 0f), new Vector2(1f, 0.08f));
        _skipFill = Fill(fillRt, new Color(1f, 0.6f, 0.24f, 0.9f));
        _skipFill.type = Image.Type.Filled;
        _skipFill.fillMethod = Image.FillMethod.Horizontal;
        _skipFill.fillAmount = 0f;
        _skipFill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);

        // full-screen black for fades: drawn over everything, including the game when the root is hidden
        _blackout = Fill(Rect("Blackout", transform, Vector2.zero, Vector2.one), new Color(0f, 0f, 0f, 0f));
        _blackout.enabled = false;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static Image Fill(RectTransform rt, Color color)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static Text Label(RectTransform rt, Font font, int size, TextAnchor anchor)
    {
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = new Color(1f, 0.96f, 0.76f);   // palette SPARK
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = 1.15f;
        t.raycastTarget = false;
        var shadow = rt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(2f, -2f);
        return t;
    }
}
