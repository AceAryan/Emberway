using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 5.6 Polish: everything that makes a parry readable and satisfying.
//   Cue       a ring that shrinks onto the attacker and closes exactly when the hit lands (Settings: Parry guide)
//   Perfect   gold screen flash, shockwave ring, radial sparks, a gold flash on Mira, controller rumble
//   Imperfect a short dull rumble
//   Label     "EARLY" / "LATE" above Mira while the guide is on, so a miss tells you which way you were off
// Everything runs on unscaled time: it keeps animating through the hit-stop freeze, which sells the impact.
public static class ParryFeedback
{
    public static readonly Color Gold = new Color(1f, 0.86f, 0.42f);
    public static readonly Color Danger = new Color(1f, 0.3f, 0.25f);

    public static bool GuideOn => Settings.Current.ParryGuide;

    // ---------------------------------------------------------------- cue ring

    public static void Cue(Transform follow, Vector3 offset, float duration, bool danger)
    {
        if (!GuideOn || follow == null || duration <= 0.02f) return;
        var go = new GameObject("Parry Cue");
        go.transform.position = follow.position + offset;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Ring;
        sr.sortingOrder = 44;
        sr.sharedMaterial = SpriteMaterial;
        go.AddComponent<CueRing>().Begin(follow, offset, duration, danger ? Danger : Gold);
    }

    private class CueRing : MonoBehaviour
    {
        private Transform _follow;
        private Vector3 _offset;
        private float _duration, _t;
        private Color _color;
        private SpriteRenderer _sr;

        public void Begin(Transform follow, Vector3 offset, float duration, Color color)
        {
            _follow = follow; _offset = offset; _duration = duration; _color = color;
            _sr = GetComponent<SpriteRenderer>();
            Step();
        }

        private void Update()
        {
            _t += Time.deltaTime;          // scaled: the ring keeps time with the attack (hit-stop pauses both)
            Step();
        }

        private void Step()
        {
            if (_follow != null) transform.position = _follow.position + _offset;
            float k = Mathf.Clamp01(_t / _duration);
            if (_t >= _duration + 0.08f || _follow == null) { Destroy(gameObject); return; }
            // shrinks from 3.2x to 0.55x: "now" is when it snaps shut; a last bright blink marks it
            float scale = Mathf.Lerp(3.2f, 0.55f, k);   // linear: the easiest speed to read and time against
            transform.localScale = Vector3.one * scale;
            Color c = _color;
            c.a = _t >= _duration ? 1f : Mathf.Lerp(0.15f, 0.9f, k);
            _sr.color = _t >= _duration ? Color.white : c;
        }
    }

    // ---------------------------------------------------------------- parry results

    public static void Perfect(Vector2 contact, SpriteRenderer mira)
    {
        ScreenFlash(new Color(1f, 0.9f, 0.6f), 0.32f, 0.14f);
        Shockwave(contact, Gold, 2.6f, 0.28f);
        Shockwave(contact, Color.white, 1.4f, 0.16f);
        Rays(contact, 18, Gold);
        Rumble(0.45f, 0.9f, 0.14f);
        if (mira != null) GoldFlash(mira);
        CameraShake.Shake(0.12f, 0.12f);
        RoomLighting.Pulse(1f);
    }

    public static void Imperfect(Vector2 contact)
    {
        Shockwave(contact, new Color(0.75f, 0.75f, 0.8f), 1.2f, 0.15f);
        Rumble(0.35f, 0.15f, 0.1f);
    }

    public static void Label(Vector3 position, string text, Color color)
    {
        if (!GuideOn) return;
        var go = new GameObject("Label " + text);
        go.transform.position = position;
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = UIKit.Font;
        tm.fontSize = 48;
        tm.characterSize = 0.045f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = color;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = UIKit.Font.material;
        mr.sortingOrder = 46;
        go.AddComponent<Floater>();
    }

    private class Floater : MonoBehaviour
    {
        private float _t;
        private TextMesh _tm;
        private Color _c;

        private void Start() { _tm = GetComponent<TextMesh>(); _c = _tm.color; }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            transform.position += Vector3.up * (0.9f * Time.unscaledDeltaTime);
            float pop = _t < 0.08f ? Mathf.Lerp(1.4f, 1f, _t / 0.08f) : 1f;
            transform.localScale = Vector3.one * pop;
            _c.a = Mathf.Clamp01(1f - (_t - 0.45f) / 0.3f);
            _tm.color = _c;
            if (_t > 0.75f) Destroy(gameObject);
        }
    }

    // ---------------------------------------------------------------- building blocks

    public static void Shockwave(Vector2 at, Color color, float size, float time)
    {
        var go = new GameObject("FX Shockwave");
        go.transform.position = at;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Ring;
        sr.sortingOrder = 41;
        sr.sharedMaterial = SpriteMaterial;
        sr.color = color;
        Runner.StartCoroutine(Grow(go.transform, sr, color, size, time));
    }

    private static IEnumerator Grow(Transform t, SpriteRenderer sr, Color color, float size, float time)
    {
        for (float e = 0f; e < time; e += Time.unscaledDeltaTime)
        {
            if (t == null) yield break;
            float k = e / time;
            t.localScale = Vector3.one * Mathf.Lerp(0.3f, size, 1f - (1f - k) * (1f - k));
            Color c = color;
            c.a = 1f - k * k;
            sr.color = c;
            yield return null;
        }
        if (t != null) Object.Destroy(t.gameObject);
    }

    public static void Rays(Vector2 at, int count, Color color)
    {
        var go = new GameObject("FX Rays");
        go.transform.position = at;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.3f;
        main.loop = false;
        main.useUnscaledTime = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(9f, 16f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, color);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;   // speed lines
        r.velocityScale = 0.045f;
        r.lengthScale = 1f;
        r.sortingOrder = 42;
        r.sharedMaterial = SpriteMaterial;
        ps.Play();
    }

    // Mira lights up gold for a blink (a copy on top, so her own tint logic is untouched).
    private static void GoldFlash(SpriteRenderer source)
    {
        if (source.sprite == null) return;
        var go = new GameObject("FX Gold Flash");
        go.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        go.transform.localScale = source.transform.lossyScale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.flipX = source.flipX;
        sr.sharedMaterial = SpriteMaterial;          // unlit: glows in dark rooms too
        sr.sortingOrder = source.sortingOrder + 1;
        Runner.StartCoroutine(FadeCopy(go.transform, sr, source.transform, 0.22f));
    }

    private static IEnumerator FadeCopy(Transform t, SpriteRenderer sr, Transform follow, float time)
    {
        for (float e = 0f; e < time; e += Time.unscaledDeltaTime)
        {
            if (t == null) yield break;
            if (follow != null) t.position = follow.position;
            float k = e / time;
            sr.color = new Color(1f, 0.92f, 0.55f, 0.85f * (1f - k));
            t.localScale = new Vector3(Mathf.Sign(t.localScale.x) * (1f + 0.25f * k) * Mathf.Abs(follow != null ? follow.lossyScale.x : 1f),
                                       (1f + 0.25f * k) * (follow != null ? follow.lossyScale.y : 1f), 1f);
            yield return null;
        }
        if (t != null) Object.Destroy(t.gameObject);
    }

    public static void ScreenFlash(Color color, float alpha, float time)
    {
        if (_flash == null)
        {
            var go = new GameObject("Screen Flash");
            Object.DontDestroyOnLoad(go);
            UIKit.MakeCanvas(go, 950);
            _flash = UIKit.Box(UIKit.Stretch(go.transform, "Flash"), Color.clear);
            _flash.raycastTarget = false;
        }
        Runner.StartCoroutine(Flash(color, alpha, time));
    }

    private static IEnumerator Flash(Color color, float alpha, float time)
    {
        for (float e = 0f; e < time; e += Time.unscaledDeltaTime)
        {
            if (_flash == null) yield break;
            color.a = alpha * (1f - e / time);
            _flash.color = color;
            yield return null;
        }
        if (_flash != null) _flash.color = Color.clear;
    }

    public static void Rumble(float low, float high, float time)
    {
        Gamepad pad = Gamepad.current;
        if (pad == null || Settings.Current.Shake <= 0) return;
        pad.SetMotorSpeeds(low, high);
        Runner.StartCoroutine(StopRumble(pad, time));
    }

    private static IEnumerator StopRumble(Gamepad pad, float time)
    {
        yield return new WaitForSecondsRealtime(time);
        pad?.SetMotorSpeeds(0f, 0f);
    }

    // ---------------------------------------------------------------- shared resources

    private static Image _flash;
    private static Sprite _ring;
    private static Material _material;
    private static FeedbackRunner _runner;

    private static MonoBehaviour Runner
    {
        get
        {
            if (_runner != null) return _runner;
            var go = new GameObject("Parry Feedback");
            Object.DontDestroyOnLoad(go);
            return _runner = go.AddComponent<FeedbackRunner>();
        }
    }

    private class FeedbackRunner : MonoBehaviour { }

    private static Material SpriteMaterial => _material != null ? _material
        : _material = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default"));

    // A crisp pixel ring (48 px, 2 px wide with a soft outer edge), built once in code.
    public static Sprite Ring
    {
        get
        {
            if (_ring != null) return _ring;
            const int n = 48;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float c = (n - 1) / 2f, r = n / 2f - 2.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Abs(Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) - r);
                    byte a = d < 1.0f ? (byte)255 : d < 2.0f ? (byte)110 : (byte)0;
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return _ring = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 32f);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _flash = null;
        _runner = null;
    }
}
