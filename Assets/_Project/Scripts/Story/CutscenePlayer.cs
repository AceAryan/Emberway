using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Storybook cutscenes: full-screen illustrated stills (Resources/Cutscenes/cut_<image>.png) that drift slowly
// (pan + zoom), captions typed out under them. Scripts are text files (Resources/Cutscenes/<id>.txt, see
// CutsceneScript).
//
//   CutscenePlayer.Play("prologue", onDone)
//
// 5.6 "living stills": shots cross-dissolve (or cut through black / a white flash), letterbox bars slide in,
// a soft vignette and film grain sit over the picture, the camera sways a little, and per-shot effects
// animate on top of the art: rising embers, flickering firelight, fireflies, twinkling stars, god rays,
// foreground dust (parallax) and the dragon blinking (cut_<image>_blink.png overlays from Tools/ArtGen).
//
// The game is paused while it plays (timeScale 0; everything here runs on unscaled time).
//   advance: Space / Enter / E / left click / gamepad A    (first press finishes the typing)
//   skip:    hold Esc / gamepad Start or B
public class CutscenePlayer : MonoBehaviour
{
    private const float TypeSpeed = 42f, SkipHold = 0.7f, Letterbox = 0.11f, CaptionBar = 0.17f;
    private const float DissolveTime = 1.1f, BlackTime = 0.55f, FlashTime = 0.8f, ArtW = 320f, ArtH = 180f;

    public static bool IsPlaying { get; private set; }
    private static CutscenePlayer _instance;

    // ---- one shot on screen (two of these, so shots can cross-dissolve) ----
    private class Particle
    {
        public RectTransform Rt;
        public Image Img;
        public Vector2 Pos, Vel;          // art pixels / per second
        public float Life, MaxLife, Size, Phase;
        public string Kind;
    }

    private class ShotView
    {
        public RectTransform Root, Fx;
        public CanvasGroup Group;
        public Image Picture, Blink;
        public CutsceneScript.Shot Shot;
        public float Time, Planned, NextBlink, BlinkLeft, EmberTimer, Shake;
        public readonly List<Particle> Particles = new List<Particle>();
        public readonly List<(Image img, float baseAlpha, float phase, bool fire)> Glows = new List<(Image, float, float, bool)>();
        public readonly List<(RectTransform rt, Image img, float angle, float phase)> Rays = new List<(RectTransform, Image, float, float)>();
        public readonly List<CutsceneScript.Effect> Emitters = new List<CutsceneScript.Effect>();
    }

    private readonly ShotView[] _views = new ShotView[2];
    private int _current;

    private CanvasGroup _root;
    private RectTransform _frame, _barTop, _barBottom, _motesLayer, _captionBlock, _more;
    private Image _blackout, _flash, _skipFill;
    private RawImage _grain;
    private Text _caption, _skipLabel;
    private CanvasGroup _captionGroup;
    private bool _skipping;
    private float _skipHeld, _bars, _grainTimer;
    private readonly List<Particle> _motes = new List<Particle>();

    private static Sprite _soft, _ray, _vignette, _fade;
    private static Texture2D _noise;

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
        _bars = 0f;
        Sfx.UI("story", 0.9f);

        // the game fades out, the letterbox slides in over black
        _root.alpha = 0f;
        foreach (ShotView v in _views) { v.Group.alpha = 0f; v.Shot = null; }
        SetCaption("", 0f);
        yield return Fade(1f, 0.4f);
        _root.alpha = 1f;
        ClearMotes();

        bool first = true;
        foreach (CutsceneScript.Shot shot in script.Shots)
        {
            if (_skipping) break;
            ShotView prev = _views[_current];
            _current = 1 - _current;
            ShotView view = _views[_current];
            Load(view, shot);

            // ---- the shot comes in ----
            CutsceneScript.Transition how = first ? CutsceneScript.Transition.Black : shot.In;
            SetCaption("", 0f);
            if (how == CutsceneScript.Transition.Dissolve)
            {
                for (float t = 0f; t < DissolveTime && !_skipping; t += Time.unscaledDeltaTime)
                {
                    view.Group.alpha = Mathf.SmoothStep(0f, 1f, t / DissolveTime);
                    TickAll(Time.unscaledDeltaTime);
                    PollSkip();
                    yield return null;
                }
            }
            else
            {
                if (!first && how == CutsceneScript.Transition.Black) yield return FadeWhileTicking(1f, BlackTime);
                prev.Group.alpha = 0f;
                view.Group.alpha = 1f;
                if (how == CutsceneScript.Transition.Flash)
                {
                    SetBlackout(0f);
                    _flash.enabled = true;
                    for (float t = 0f; t < FlashTime && !_skipping; t += Time.unscaledDeltaTime)
                    {
                        float k = t / FlashTime;
                        _flash.color = new Color(1f, 0.97f, 0.88f, (1f - k) * (1f - k));
                        TickAll(Time.unscaledDeltaTime);
                        PollSkip();
                        yield return null;
                    }
                    _flash.enabled = false;
                }
                else yield return FadeWhileTicking(0f, first ? 0.9f : BlackTime);
            }
            prev.Group.alpha = 0f;
            Clear(prev);
            view.Group.alpha = 1f;
            first = false;

            // ---- its captions ----
            foreach (string caption in shot.Captions)
            {
                if (_skipping) break;
                float read = CutsceneScript.ReadingTime(caption);
                float shown = 0f, typed = 0f;
                bool complete = false;
                _more.gameObject.SetActive(false);
                while (!_skipping)
                {
                    float dt = Time.unscaledDeltaTime;
                    shown += dt;
                    TickAll(dt);
                    PollSkip();
                    float appear = Mathf.Clamp01(shown / 0.3f);
                    if (!complete)
                    {
                        typed += dt * TypeSpeed;
                        int n = Mathf.Min(caption.Length, Mathf.FloorToInt(typed));
                        if (AdvancePressed()) n = caption.Length;
                        complete = n >= caption.Length;
                        // the rest of the line is there but invisible, so the text never re-wraps while typing
                        SetCaption(caption.Substring(0, n) + "<color=#00000000>" + caption.Substring(n) + "</color>", appear);
                        yield return null;
                        continue;
                    }
                    SetCaption(caption, appear);
                    _more.gameObject.SetActive(true);
                    _more.anchoredPosition = new Vector2(0f, 10f + Mathf.Sin(Time.unscaledTime * 5f) * 5f);
                    if (AdvancePressed() || shown >= read) break;
                    yield return null;
                }
                _more.gameObject.SetActive(false);
                // the line fades out before the next
                for (float t = 0f; t < 0.18f && !_skipping; t += Time.unscaledDeltaTime)
                {
                    _captionGroup.alpha = 1f - t / 0.18f;
                    TickAll(Time.unscaledDeltaTime);
                    yield return null;
                }
                SetCaption("", 0f);
            }
        }

        // ---- back to the game: picture to black, bars slide away ----
        SetCaption("", 0f);
        _more.gameObject.SetActive(false);
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
        {
            SetBlackout(Mathf.Max(_blackout.enabled ? _blackout.color.a : 0f, t / 0.6f));
            TickAll(Time.unscaledDeltaTime, retract: true);
            yield return null;
        }
        SetBlackout(1f);
        foreach (ShotView v in _views) { Clear(v); v.Group.alpha = 0f; }
        ClearMotes();
        _skipFill.fillAmount = 0f;
        _flash.enabled = false;
        _root.alpha = 0f;
        _bars = 0f;
        Time.timeScale = oldTimeScale > 0f ? oldTimeScale : 1f;
        IsPlaying = false;
        yield return Fade(0f, 0.6f);
        onDone?.Invoke();
    }

    private IEnumerator FadeWhileTicking(float target, float time)
    {
        _blackout.enabled = true;
        float start = _blackout.color.a;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            SetBlackout(Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / time)));
            TickAll(Time.unscaledDeltaTime);
            PollSkip();
            if (_skipping) break;
            yield return null;
        }
        SetBlackout(target);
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

    private void SetCaption(string text, float appear)
    {
        _caption.text = text;
        _captionGroup.alpha = appear;
        _captionBlock.anchoredPosition = new Vector2(0f, -12f * (1f - appear) * (1f - appear));
    }

    // ---------------------------------------------------------------- shots

    private void Load(ShotView v, CutsceneScript.Shot shot)
    {
        Clear(v);
        v.Shot = shot;
        v.Time = 0f;
        v.Planned = DissolveTime;
        foreach (string c in shot.Captions) v.Planned += CutsceneScript.ReadingTime(c) + 0.2f;
        v.Picture.sprite = LoadPicture("cut_" + shot.Image, true);
        v.Picture.enabled = v.Picture.sprite != null;
        v.Blink.sprite = null;
        v.Blink.enabled = false;
        v.Shake = 0f;
        v.NextBlink = UnityEngine.Random.Range(1.2f, 2.5f);
        v.Root.SetAsLastSibling();   // the incoming shot dissolves in over the old one

        foreach (CutsceneScript.Effect fx in shot.Effects)
        {
            switch (fx.Kind)
            {
                case "embers": v.Emitters.Add(fx); break;
                case "fireflies": SpawnFireflies(v, fx); break;
                case "glow": AddGlow(v, fx); break;
                case "twinkle": SpawnTwinkles(v, fx.Arg(0, 70f)); break;
                case "rays": AddRays(v, fx.Arg(0, 160f), fx.Arg(1, 90f)); break;
                case "motes": SpawnMotes(); break;
                case "blink": v.Blink.sprite = LoadPicture("cut_" + shot.Image + "_blink", false); break;
                case "shake": v.Shake = 1f; break;
            }
        }
        ApplyFraming(v);
    }

    private void Clear(ShotView v)
    {
        foreach (Transform child in v.Fx) Destroy(child.gameObject);
        v.Particles.Clear();
        v.Glows.Clear();
        v.Rays.Clear();
        v.Emitters.Clear();
        v.Blink.enabled = false;
        v.Shot = null;
    }

    private static Sprite LoadPicture(string name, bool warn)
    {
        Sprite[] sprites = Resources.LoadAll<Sprite>("Cutscenes/" + name);
        if (sprites.Length == 0 && warn) Debug.LogWarning($"[Cutscene] No picture Resources/Cutscenes/{name}.png");
        return sprites.Length > 0 ? sprites[0] : null;
    }

    private void TickAll(float dt, bool retract = false)
    {
        _bars = Mathf.MoveTowards(_bars, retract ? 0f : 1f, dt / 0.7f);
        float b = Mathf.SmoothStep(0f, 1f, _bars);
        _barTop.anchorMin = new Vector2(0f, 1f - Letterbox * b);
        _barBottom.anchorMax = new Vector2(1f, CaptionBar * b);

        foreach (ShotView v in _views)
            if (v.Shot != null && v.Group.alpha > 0.001f) TickView(v, dt);
        TickMotes(dt);

        _grainTimer -= dt;
        if (_grainTimer <= 0f)
        {
            _grainTimer = 1f / 24f;   // film grain at 24 fps
            Rect r = _grain.uvRect;
            _grain.uvRect = new Rect(UnityEngine.Random.value, UnityEngine.Random.value, r.width, r.height);
        }
    }

    private void TickView(ShotView v, float dt)
    {
        v.Time += dt;
        ApplyFraming(v);

        // the dragon blinks
        if (v.Blink.sprite != null)
        {
            if (v.BlinkLeft > 0f)
            {
                v.BlinkLeft -= dt;
                if (v.BlinkLeft <= 0f) v.Blink.enabled = false;
            }
            else if ((v.NextBlink -= dt) <= 0f)
            {
                v.Blink.enabled = true;
                v.BlinkLeft = 0.13f;
                v.NextBlink = UnityEngine.Random.value < 0.25f ? 0.25f : UnityEngine.Random.Range(2.2f, 4.8f);   // sometimes a double blink
            }
        }

        // ember emitters (~16 sparks a second each)
        if (v.Emitters.Count > 0)
        {
            v.EmberTimer -= dt;
            while (v.EmberTimer <= 0f)
            {
                v.EmberTimer += 1f / (16f * v.Emitters.Count);
                CutsceneScript.Effect e = v.Emitters[UnityEngine.Random.Range(0, v.Emitters.Count)];
                float spread = e.Arg(2, 10f);
                SpawnEmber(v, new Vector2(e.Arg(0, 160f) + UnityEngine.Random.Range(-spread, spread), e.Arg(1, 120f)));
            }
        }

        float now = Time.unscaledTime;
        for (int i = v.Particles.Count - 1; i >= 0; i--)
        {
            Particle p = v.Particles[i];
            p.Life += dt;
            if (p.MaxLife > 0f && p.Life >= p.MaxLife)
            {
                Destroy(p.Rt.gameObject);
                v.Particles.RemoveAt(i);
                continue;
            }
            float k = p.MaxLife > 0f ? p.Life / p.MaxLife : 0f;
            switch (p.Kind)
            {
                case "ember":
                    p.Vel.x += Mathf.Sin(now * 3f + p.Phase) * 14f * dt;
                    p.Pos += p.Vel * dt;
                    p.Img.color = k < 0.3f ? Color.Lerp(Spark, Ember, k / 0.3f) : Color.Lerp(Ember, new Color(0.76f, 0.25f, 0.12f, 0f), (k - 0.3f) / 0.7f);
                    break;
                case "firefly":
                    p.Pos += new Vector2(Mathf.Sin(now * 0.7f + p.Phase), Mathf.Cos(now * 0.53f + p.Phase * 1.7f)) * 6f * dt;
                    float on = Mathf.Clamp01(Mathf.Sin(now * 1.6f + p.Phase * 3f) * 1.6f);
                    p.Img.color = new Color(0.91f, 1f, 0.6f, on * (p.Size > 2f ? 0.22f : 1f));
                    break;
                case "twinkle":
                    float tw = 0.35f + 0.65f * Mathf.Pow(Mathf.Abs(Mathf.Sin(now * (0.8f + p.Phase % 1.3f) + p.Phase)), 6f);
                    p.Img.color = new Color(0.81f, 0.89f, 0.85f, tw);
                    break;
            }
            Place(v, p.Rt, p.Pos, p.Size);
        }

        foreach (var g in v.Glows)
        {
            float flicker = g.fire
                ? 0.8f + 0.35f * Mathf.PerlinNoise(now * 4f + g.phase, g.phase) + 0.1f * Mathf.Sin(now * 17f + g.phase)
                : 0.85f + 0.15f * Mathf.Sin(now * 1.4f + g.phase);
            Color c = g.img.color;
            c.a = g.baseAlpha * flicker;
            g.img.color = c;
        }
        foreach (var r in v.Rays)
        {
            r.rt.localRotation = Quaternion.Euler(0f, 0f, r.angle + Mathf.Sin(now * 0.25f + r.phase) * 6f);
            r.img.color = new Color(1f, 0.97f, 0.85f, 0.07f + 0.05f * Mathf.Sin(now * 0.8f + r.phase * 2f));
        }
    }

    // Ken Burns: ease between the two framings over the shot, plus a gentle hand-held sway (and a rumble).
    private void ApplyFraming(ShotView v)
    {
        CutsceneScript.Shot shot = v.Shot;
        if (shot == null) return;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v.Time / Mathf.Max(1f, v.Planned)));
        float zoom = Mathf.Lerp(shot.From.Zoom, shot.To.Zoom, k);
        float x = Mathf.Lerp(shot.From.X, shot.To.X, k), y = Mathf.Lerp(shot.From.Y, shot.To.Y, k);
        float t = v.Time;
        x += (Mathf.Sin(t * 0.37f) * 0.6f + Mathf.Sin(t * 0.91f + 1.3f) * 0.4f) * 0.0035f;
        y += (Mathf.Sin(t * 0.29f + 2.1f) * 0.6f + Mathf.Sin(t * 0.77f) * 0.4f) * 0.003f;
        if (v.Shake > 0f)
        {
            x += (Mathf.PerlinNoise(t * 9f, 0.3f) - 0.5f) * 0.008f;
            y += (Mathf.PerlinNoise(0.7f, t * 9f) - 0.5f) * 0.008f;
        }
        zoom = Mathf.Max(zoom, 1.02f);   // never show an edge while swaying
        Rect r = _frame.rect;
        v.Root.localScale = new Vector3(zoom, zoom, 1f);
        v.Root.anchoredPosition = new Vector2(x * r.width, y * r.height);
        if (v == _views[_current]) _motesLayer.anchoredPosition = new Vector2(x * r.width * 1.8f, y * r.height * 1.8f);   // parallax: closer to the camera
    }

    // ---------------------------------------------------------------- effects

    private static readonly Color Spark = new Color32(0xff, 0xf4, 0xc2, 0xff), Ember = new Color32(0xff, 0x9a, 0x3c, 0xff);

    private static Color Named(string name) => name switch
    {
        "spark" => Spark,
        "moon" => new Color32(0xef, 0xe9, 0xcf, 0xff),
        "wing" => new Color32(0xf0, 0x8a, 0x5d, 0xff),
        "aurora" => new Color32(0x9f, 0xf5, 0xe0, 0xff),
        "crystal" => new Color32(0xcf, 0xc4, 0xff, 0xff),
        "window" => new Color32(0xff, 0xd2, 0x7a, 0xff),
        _ => Ember,
    };

    // Art pixel (x right, y DOWN, 320x180) -> position on the picture.
    private static void Place(ShotView v, RectTransform rt, Vector2 art, float sizeArt)
    {
        Rect r = v.Fx.rect;
        float px = r.width / ArtW;
        rt.anchoredPosition = new Vector2((art.x / ArtW - 0.5f) * r.width, (0.5f - art.y / ArtH) * r.height);
        rt.sizeDelta = new Vector2(sizeArt * px, sizeArt * px);
    }

    private Particle NewParticle(ShotView v, string kind, Vector2 pos, float size, Sprite sprite)
    {
        var rt = new GameObject(kind, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(v.Fx, false);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        var p = new Particle { Rt = rt, Img = img, Pos = pos, Size = size, Kind = kind, Phase = UnityEngine.Random.value * 10f };
        v.Particles.Add(p);
        Place(v, rt, pos, size);
        return p;
    }

    private void SpawnEmber(ShotView v, Vector2 at)
    {
        Particle p = NewParticle(v, "ember", at, UnityEngine.Random.value < 0.3f ? 2f : 1f, UIKit.WhiteSprite);
        p.Vel = new Vector2(UnityEngine.Random.Range(-6f, 6f), -UnityEngine.Random.Range(16f, 34f));
        p.MaxLife = UnityEngine.Random.Range(1.1f, 2.4f);
        p.Img.color = Spark;
    }

    private void SpawnFireflies(ShotView v, CutsceneScript.Effect e)
    {
        float x0 = e.Arg(0, 0f), y0 = e.Arg(1, 100f), x1 = e.Arg(2, 320f), y1 = e.Arg(3, 175f);
        for (int i = 0; i < 12; i++)
        {
            var pos = new Vector2(UnityEngine.Random.Range(x0, x1), UnityEngine.Random.Range(y0, y1));
            Particle halo = NewParticle(v, "firefly", pos, 7f, Soft);                // a soft halo...
            Particle dot = NewParticle(v, "firefly", pos, 1f, UIKit.WhiteSprite);   // ...around a 1 px light
            dot.Phase = halo.Phase;
        }
    }

    private void SpawnTwinkles(ShotView v, float ymax)
    {
        for (int i = 0; i < 26; i++)
            NewParticle(v, "twinkle", new Vector2(UnityEngine.Random.Range(0f, ArtW), UnityEngine.Random.Range(2f, ymax)),
                        UnityEngine.Random.value < 0.2f ? 2f : 1f, UIKit.WhiteSprite);
    }

    private void AddGlow(ShotView v, CutsceneScript.Effect e)
    {
        var rt = new GameObject("Glow", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(v.Fx, false);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = Soft;
        img.raycastTarget = false;
        string color = e.Color ?? "ember";
        Color c = Named(color);
        bool fire = color == "ember" || color == "window";
        float baseAlpha = fire || color == "wing" ? 0.32f : 0.24f;
        img.color = new Color(c.r, c.g, c.b, baseAlpha);
        Place(v, rt, new Vector2(e.Arg(0, 160f), e.Arg(1, 90f)), e.Arg(2, 30f) * 2f);
        v.Glows.Add((img, baseAlpha, UnityEngine.Random.value * 10f, fire));
    }

    private void AddRays(ShotView v, float x, float y)
    {
        float px = v.Fx.rect.width / ArtW;
        for (int i = 0; i < 6; i++)
        {
            var rt = new GameObject("Ray", typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(v.Fx, false);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Ray;
            img.raycastTarget = false;
            Place(v, rt, new Vector2(x, y), 1f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(UnityEngine.Random.Range(14f, 26f) * px, 230f * px);
            float angle = -75f + i * 30f + UnityEngine.Random.Range(-8f, 8f);
            v.Rays.Add((rt, img, angle, UnityEngine.Random.value * 10f));
        }
    }

    // Foreground dust: big, soft, slow, out of focus, on the screen layer (moves more than the picture).
    private void SpawnMotes()
    {
        if (_motes.Count > 0) return;
        for (int i = 0; i < 16; i++)
        {
            var rt = new GameObject("Mote", typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(_motesLayer, false);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Soft;
            img.raycastTarget = false;
            float size = UnityEngine.Random.Range(14f, 46f);
            rt.sizeDelta = new Vector2(size, size);
            _motes.Add(new Particle
            {
                Rt = rt, Img = img, Size = size, Kind = "mote", Phase = UnityEngine.Random.value * 10f,
                Pos = new Vector2(UnityEngine.Random.Range(-1000f, 1000f), UnityEngine.Random.Range(-560f, 560f)),
                Vel = new Vector2(UnityEngine.Random.Range(6f, 22f), UnityEngine.Random.Range(-8f, 8f)),
            });
        }
    }

    private void TickMotes(float dt)
    {
        float now = Time.unscaledTime;
        foreach (Particle p in _motes)
        {
            p.Pos += (p.Vel + new Vector2(0f, Mathf.Sin(now * 0.6f + p.Phase) * 10f)) * dt;
            if (p.Pos.x > 1050f) p.Pos.x = -1050f;
            p.Rt.anchoredPosition = p.Pos;
            p.Img.color = new Color(1f, 0.93f, 0.8f, 0.09f + 0.05f * Mathf.Sin(now * 0.9f + p.Phase));
        }
    }

    private void ClearMotes()
    {
        foreach (Particle p in _motes) if (p.Rt != null) Destroy(p.Rt.gameObject);
        _motes.Clear();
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

    // ---------------------------------------------------------------- generated sprites

    private static Sprite Soft => _soft != null ? _soft : _soft = MakeSprite(64, 64, (u, v) =>
    {
        float d = Mathf.Clamp01(Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f);
        return Mathf.Pow(1f - d, 2.2f);
    });

    private static Sprite Ray => _ray != null ? _ray : _ray = MakeSprite(16, 64, (u, v) =>
        Mathf.Pow(1f - Mathf.Abs(u - 0.5f) * 2f, 1.5f) * Mathf.Pow(1f - v, 1.4f) * Mathf.Clamp01(v * 8f));

    private static Sprite Vignette => _vignette != null ? _vignette : _vignette = MakeSprite(128, 72, (u, v) =>
    {
        float dx = (u - 0.5f) * 1.6f, dy = (v - 0.5f) * 1.6f;
        return Mathf.SmoothStep(0.35f, 1.15f, Mathf.Sqrt(dx * dx + dy * dy)) * 0.75f;
    });

    // The top edge of the caption bar: picture -> bar, softly.
    private static Sprite FadeUp => _fade != null ? _fade : _fade = MakeSprite(4, 64, (u, v) => Mathf.Pow(1f - v, 1.6f));

    private static Texture2D Noise
    {
        get
        {
            if (_noise != null) return _noise;
            _noise = new Texture2D(128, 128, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[128 * 128];
            var rng = new System.Random(7);
            for (int i = 0; i < px.Length; i++)
            {
                byte g = (byte)rng.Next(0, 256);
                px[i] = new Color32(g, g, g, (byte)rng.Next(0, 90));
            }
            _noise.SetPixels32(px);
            _noise.Apply();
            return _noise;
        }
    }

    private static Sprite MakeSprite(int w, int h, Func<float, float, float> alpha)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha((x + 0.5f) / w, (y + 0.5f) / h)));
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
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
        Font font = UIKit.Font;

        RectTransform root = Rect("Root", transform, Vector2.zero, Vector2.one);
        _root = root.gameObject.AddComponent<CanvasGroup>();
        _root.alpha = 0f;
        _root.blocksRaycasts = false;
        Fill(Rect("Background", root, Vector2.zero, Vector2.one), Color.black);

        // the pictures: always cover the screen at 16:9, scaled/panned for the drift; two for cross-dissolves
        _frame = Rect("Frame", root, Vector2.zero, Vector2.one);
        var fitter = _frame.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 16f / 9f;
        for (int i = 0; i < 2; i++)
        {
            var v = new ShotView { Root = Rect("Shot" + i, _frame, Vector2.zero, Vector2.one) };
            v.Group = v.Root.gameObject.AddComponent<CanvasGroup>();
            v.Group.alpha = 0f;
            v.Picture = Fill(Rect("Picture", v.Root, Vector2.zero, Vector2.one), Color.white);
            v.Blink = Fill(Rect("Blink", v.Root, Vector2.zero, Vector2.one), Color.white);
            v.Blink.enabled = false;
            v.Fx = Rect("Fx", v.Root, Vector2.zero, Vector2.one);
            _views[i] = v;
        }

        // screen-space layers over the picture
        _motesLayer = Rect("Motes", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        Image vignette = Fill(Rect("Vignette", root, Vector2.zero, Vector2.one), new Color(0.04f, 0.02f, 0.05f, 1f));
        vignette.sprite = Vignette;
        _grain = Rect("Grain", root, Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
        _grain.texture = Noise;
        _grain.color = new Color(1f, 1f, 1f, 0.07f);
        _grain.uvRect = new Rect(0f, 0f, 1920f / 128f / 3f, 1080f / 128f / 3f);
        _grain.raycastTarget = false;

        // letterbox bars (slide in); the lower one carries the caption
        _barTop = Rect("Bar Top", root, new Vector2(0f, 1f), Vector2.one);
        Fill(_barTop, Color.black);
        _barBottom = Rect("Bar Bottom", root, Vector2.zero, new Vector2(1f, 0f));
        Fill(_barBottom, new Color(0f, 0f, 0f, 0.94f));
        Image soften = Fill(Rect("Soften", _barBottom, new Vector2(0f, 1f), new Vector2(1f, 1f)), new Color(0f, 0f, 0f, 0.94f));
        soften.sprite = FadeUp;
        soften.rectTransform.pivot = new Vector2(0.5f, 0f);
        soften.rectTransform.sizeDelta = new Vector2(0f, 90f);

        _captionBlock = Rect("Caption", root, new Vector2(0.12f, 0f), new Vector2(0.88f, CaptionBar));
        _captionGroup = _captionBlock.gameObject.AddComponent<CanvasGroup>();
        RectTransform divider = UIKit.Rect(_captionBlock, "Divider", new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(256f, 40f));
        UIKit.Divider(divider).color = new Color(1f, 1f, 1f, 0.8f);
        _caption = Label(Rect("Text", _captionBlock, new Vector2(0f, 0f), new Vector2(1f, 0.86f)), font, 40, TextAnchor.MiddleCenter);
        _caption.supportRichText = true;
        _more = UIKit.Rect(_captionBlock, "More", new Vector2(0.98f, 0f), Vector2.zero, new Vector2(28f, 32f), new Vector2(0.5f, 0f));
        UIKit.Icon(_more, UIKit.Plain("cursor")).rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
        _more.gameObject.SetActive(false);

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

        // white flash (evolutions), then full-screen black for fades: over everything, including the game
        _flash = Fill(Rect("Flash", transform, Vector2.zero, Vector2.one), Color.white);
        _flash.enabled = false;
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
        shadow.effectColor = new Color(0.17f, 0.11f, 0.18f, 0.95f);   // palette OUTLINE
        shadow.effectDistance = new Vector2(3f, -3f);
        return t;
    }
}
