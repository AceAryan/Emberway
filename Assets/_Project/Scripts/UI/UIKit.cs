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
    public static Font Font => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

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
        shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        shadow.effectDistance = new Vector2(2f, -2f);
        return t;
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
