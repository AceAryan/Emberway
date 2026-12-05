using UnityEngine;

// Small world-space bar above a fighter showing posture. Hidden at 0, orange as it fills,
// flashing white/teal while broken. Built from code (two SpriteRenderers), no prefab or art needed.
public class PostureBar : MonoBehaviour
{
    private const float Width = 0.875f;      // 28 px at 32 PPU
    private const float Height = 0.0625f;    // 2 px
    private static readonly Color Back = new Color32(0x2b, 0x1d, 0x2e, 0xff);       // palette OUTLINE
    private static readonly Color Fill = new Color32(0xff, 0x9a, 0x3c, 0xff);       // palette EMBER
    private static readonly Color Danger = new Color32(0xd9, 0x42, 0x3a, 0xff);     // palette DRAGON
    private static readonly Color BrokenA = new Color32(0xff, 0xf4, 0xc2, 0xff);    // palette SPARK
    private static readonly Color BrokenB = new Color32(0x6f, 0xd3, 0xd0, 0xff);    // palette HAIR_TIP

    private static Sprite _pixel;

    private PostureComponent _posture;
    private SpriteRenderer _back;
    private SpriteRenderer _fill;

    public static PostureBar Create(PostureComponent posture, float heightAbove = 0.8f)
    {
        var root = new GameObject("PostureBar");
        root.transform.SetParent(posture.transform, false);
        root.transform.localPosition = new Vector3(0f, heightAbove, 0f);

        var bar = root.AddComponent<PostureBar>();
        bar._posture = posture;
        bar._back = MakeRenderer(root.transform, "Back", Back, 60);
        bar._fill = MakeRenderer(root.transform, "Fill", Fill, 61);
        bar._back.transform.localScale = new Vector3(Width + 0.0625f, Height + 0.0625f, 1f);
        bar._back.transform.localPosition = new Vector3(-(Width + 0.0625f) * 0.5f, 0f, 0f);
        bar._fill.transform.localPosition = new Vector3(-Width * 0.5f, 0f, 0f);
        return bar;
    }

    private static SpriteRenderer MakeRenderer(Transform parent, string name, Color color, int order)
    {
        if (_pixel == null)   // 1x1-unit white sprite, pivot on the LEFT so scaling grows rightward
            _pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0f, 0.5f), 4f);
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _pixel;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    private void LateUpdate()
    {
        // Undo the parent's facing flip so the bar always fills left -> right.
        float parentSign = Mathf.Sign(transform.parent.localScale.x);
        transform.localScale = new Vector3(parentSign, 1f, 1f);

        PostureMeter meter = _posture.Meter;
        if (meter == null) return;
        bool visible = meter.IsBroken || meter.Current > 0.01f;
        _back.enabled = _fill.enabled = visible;
        if (!visible) return;

        float t = meter.IsBroken ? 1f : meter.Normalized;
        _fill.transform.localScale = new Vector3(Width * t, Height, 1f);
        _fill.color = meter.IsBroken
            ? (Mathf.Repeat(Time.time, 0.2f) < 0.1f ? BrokenA : BrokenB)
            : Color.Lerp(Fill, Danger, Mathf.InverseLerp(0.6f, 1f, t));
    }
}
