using System;
using UnityEngine;
using UnityEngine.UI;

// Phase 9: the closing credits after the finale: a slow scroll over black with the run's numbers at the end.
// Confirm speeds it up; it ends by itself.
public class Credits : MonoBehaviour
{
    private static readonly string[] Lines =
    {
        "<size=96><color=#ff9a3c><b>EMBERWAY</b></color></size>", "<i>the long way home</i>", "", "", "",
        "<color=#ff9a3c>Story & direction</color>", "AceAryan", "", "",
        "<color=#ff9a3c>Mira</color>", "a girl from the edge of the wood", "",
        "<color=#ff9a3c>The little dragon</color>", "who is home now", "",
        "<color=#ff9a3c>The hunters</color>", "who should find honest work", "",
        "<color=#ff9a3c>Gloomwing</color>", "mother of the Hollows", "",
        "<color=#ff9a3c>The Ashen Warden</color>", "keeper of the Heights", "", "",
        "<color=#ff9a3c>Art, sound and music</color>", "drawn and synthesized from code in this project", "", "",
        "<color=#ff9a3c>Made with</color>", "Unity 6 · URP 2D · the Input System · Cinemachine", "", "", "",
    };

    private RectTransform _scroll;
    private Action _onDone;
    private float _speed = 70f, _end;
    private Image _fade;
    private bool _closing;
    private float _prevTimeScale;

    public static void Show(SaveData data, Action onDone)
    {
        var go = new GameObject("Credits");
        DontDestroyOnLoad(go);
        var c = go.AddComponent<Credits>();
        c._onDone = onDone;
        c.Build(data);
    }

    private void Build(SaveData data)
    {
        _prevTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        UIKit.MakeCanvas(gameObject, 1200);
        UIKit.Box(UIKit.Stretch(transform, "Black"), Color.black);
        _scroll = UIKit.Rect(transform, "Scroll", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1600f, 10f), new Vector2(0.5f, 1f));
        float y = 0f;
        var all = new System.Collections.Generic.List<string>(Lines);
        if (data != null)
        {
            all.Add("<color=#ff9a3c>Your journey</color>");
            all.Add($"{SlotSummary.FormatTime(data.PlayTime)}   ·   {data.LitHearths.Count} hearths lit   ·   {data.HeartShards} heart shards   ·   {data.Skills.Count} skills");
            all.Add(""); all.Add(""); all.Add("");
        }
        all.Add("<i>Thank you for walking her home.</i>");
        foreach (string line in all)
        {
            float h = line.Contains("size=96") ? 130f : 60f;
            Text t = UIKit.Label(UIKit.Rect(_scroll, "Line", new Vector2(0.5f, 1f), new Vector2(0f, -y - h * 0.5f), new Vector2(1600f, h)),
                                 line, 40, UIKit.Paper);
            t.supportRichText = true;
            y += h;
        }
        _end = y + 1080f;
        _fade = UIKit.Box(UIKit.Stretch(transform, "Fade"), Color.clear);
    }

    private void Update()
    {
        Time.timeScale = 0f;
        float speed = _speed * (MenuInput.Confirm() || IsHeld() ? 4f : 1f);
        _scroll.anchoredPosition += new Vector2(0f, speed * Time.unscaledDeltaTime);
        if (_scroll.anchoredPosition.y >= _end - 540f && !_closing) _closing = true;
        if (_closing)
        {
            Color c = _fade.color;
            c = Color.black;
            c.a = Mathf.Min(1f, _fade.color.a + Time.unscaledDeltaTime / 1.5f);
            _fade.color = c;
            if (c.a >= 1f) Finish();
        }
    }

    private static bool IsHeld()
    {
        var k = UnityEngine.InputSystem.Keyboard.current;
        var g = UnityEngine.InputSystem.Gamepad.current;
        return (k != null && (k.spaceKey.isPressed || k.enterKey.isPressed)) || (g != null && g.buttonSouth.isPressed);
    }

    private void Finish()
    {
        Time.timeScale = _prevTimeScale <= 0f ? 1f : _prevTimeScale;
        Action done = _onDone;
        _onDone = null;
        Destroy(gameObject);
        done?.Invoke();
    }
}
