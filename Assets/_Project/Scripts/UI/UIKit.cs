using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Helpers for UI built from code (menus, HUD widgets): no prefabs or scene wiring needed.
// All code-built screens use a 1920x1080 reference canvas that scales with the window.
public static class UIKit
{
    public static readonly Color Ink = new Color32(0x2b, 0x1d, 0x2e, 0xff);       // palette OUTLINE
    public static readonly Color Paper = new Color32(0xf4, 0xf1, 0xea, 0xff);     // palette HAIR
    public static readonly Color Gold = new Color32(0xff, 0xf4, 0xc2, 0xff);      // palette SPARK
    public static readonly Color Ember = new Color32(0xff, 0x9a, 0x3c, 0xff);
    public static readonly Color Muted = new Color32(0x8d, 0x8f, 0x98, 0xff);     // palette METAL
    public static readonly Color Panel = new Color(0.08f, 0.06f, 0.09f, 0.92f);
    public static readonly Color Dim = new Color(0f, 0f, 0f, 0.55f);

    private static Font _font;
    // 5.6 Polish: Pixelify Sans (SIL Open Font License, Resources/Fonts/OFL.txt): a pixel font that matches the art.
    public static Font Font => _font != null ? _font
        : (_font = Resources.Load<Font>("Fonts/PixelifySans") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

    // Plain white sprite: Image.Type.Filled (bars) needs a sprite to fill.
    private static Sprite _white;
    public static Sprite WhiteSprite => _white != null ? _white
        : (_white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f)));

    public static Canvas MakeCanvas(GameObject go, int sortingOrder)
    {
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    // A child rect anchored at `anchor` (0..1), positioned relative to it.
    public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot ?? anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(Transform parent, string name)
    {
        RectTransform rt = Rect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image Box(RectTransform rt, Color color)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Text Label(RectTransform rt, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
    {
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        var shadow = rt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.17f, 0.11f, 0.18f, 0.9f);   // a hard, ink-coloured pixel drop shadow
        shadow.effectDistance = new Vector2(3f, -3f);
        return t;
    }

    // ------------------------------------------------------------------ 5.6 Polish: framed UI

    // Art pixels are drawn 4 screen units wide on the 1920x1080 canvas (100 units per sprite unit / 32 ppu / 4).
    public const float PixelScale = 4f;
    private static readonly Dictionary<string, Sprite> _sliced = new Dictionary<string, Sprite>();

    // A 9-slice sprite from Resources/UI/uikit_<name>.png (Tools/ArtGen/ui_kit.py); null if the art is missing.
    public static Sprite Sliced(string name, int border)
    {
        if (_sliced.TryGetValue(name, out Sprite s) && s != null) return s;
        var tex = Resources.Load<Texture2D>("UI/uikit_" + name);
        if (tex == null) return null;
        tex.filterMode = FilterMode.Point;
        s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 32f, 0,
                          SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        _sliced[name] = s;
        return s;
    }

    public static Sprite Plain(string name)
    {
        var tex = Resources.Load<Texture2D>("UI/uikit_" + name);
        if (tex == null) return null;
        tex.filterMode = FilterMode.Point;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 32f);
    }

    private static Image SlicedImage(RectTransform rt, Sprite sprite, Color color, Color fallback)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.raycastTarget = false;
        if (sprite == null) { img.color = fallback; return img; }
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 100f / 32f / PixelScale;
        img.color = color;
        return img;
    }

    // The gold-trimmed panel for menus, dialogue and notices (falls back to the flat Panel colour).
    // Pops in (UIPop) each time it is shown.
    public static Image Frame(RectTransform rt, float alpha = 0.95f, bool pop = true)
    {
        Image img = SlicedImage(rt, Sliced("panel", 8), new Color(1f, 1f, 1f, alpha), Panel);
        if (pop) PopIn(rt);
        return img;
    }

    // A frame for HUD bars; the fill goes inside it.
    // A frame for HUD bars (2 art px = 8 units of border): give it 8 units more height than the fill, fill inset 4.
    public static Image BarFrame(RectTransform rt) => SlicedImage(rt, Sliced("bar", 2), Color.white, Ink);

    // The highlighted menu row.
    public static Image SelectFrame(RectTransform rt) => SlicedImage(rt, Sliced("select", 5), Color.white, new Color(1f, 0.6f, 0.25f, 0.25f));

    // 5.6 skill trees: a node frame (capstones get the double gold rim).
    public static Image NodeFrame(RectTransform rt, bool capstone) =>
        SlicedImage(rt, capstone ? Sliced("cap", 7) : Sliced("node", 5), Color.white, Panel);

    // A small ornamental rule (title, headings).
    public static Image Divider(RectTransform rt)
    {
        var img = Icon(rt, Plain("divider"));
        img.preserveAspect = false;
        if (img.sprite == null) img.enabled = false;
        return img;
    }

    // Panels "pop" open: fade in and settle from 94 % scale (unscaled time, works while paused).
    public static void PopIn(RectTransform rt, float time = 0.16f)
    {
        UIPop pop = rt.GetComponent<UIPop>() ?? rt.gameObject.AddComponent<UIPop>();
        pop.Play(time);
    }

    public static Image Icon(RectTransform rt, Sprite sprite)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }
}
