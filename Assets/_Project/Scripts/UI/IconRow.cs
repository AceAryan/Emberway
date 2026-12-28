using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// A left-to-right row of UI Images (hearts, ember pips...) with a "pop" animation per icon.
// Plain C# helper owned by a HUD MonoBehaviour, which feeds it sprites and ticks it.
public class IconRow
{
    private readonly RectTransform _parent;
    private readonly string _name;
    private readonly float _width;
    private readonly float _height;
    private readonly float _spacing;
    private readonly List<Image> _icons = new List<Image>();
    private readonly List<float> _popTimers = new List<float>();

    public int Count => _icons.Count;

    public IconRow(RectTransform parent, string name, float width, float height, float spacing)
    {
        _parent = parent;
        _name = name;
        _width = width;
        _height = height;
        _spacing = spacing;
    }

    // Shows exactly `count` icons, creating more when needed.
    public void EnsureCount(int count)
    {
        while (_icons.Count < count)
        {
            int i = _icons.Count;
            var go = new GameObject($"{_name} {i + 1}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_parent, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);   // top-left of the parent
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(_width, _height);
            rt.anchoredPosition = new Vector2(_width * 0.5f + i * (_width + _spacing), -_height * 0.5f);

            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            _icons.Add(img);
            _popTimers.Add(0f);
        }
        for (int i = 0; i < _icons.Count; i++)
            _icons[i].enabled = i < count;
    }

    public void SetSprite(int index, Sprite sprite) => _icons[index].sprite = sprite;

    public void Pop(int index, float duration) => _popTimers[index] = duration;

    // Direct scale (e.g. a heartbeat); ignored while that icon is popping.
    public void SetScale(int index, float scale)
    {
        if (_popTimers[index] <= 0f) _icons[index].rectTransform.localScale = Vector3.one * scale;
    }

    // Call every frame with unscaled delta time (so pops play during pause / hit-stop).
    public void Tick(float unscaledDeltaTime, float popScale, float popDuration)
    {
        for (int i = 0; i < _icons.Count; i++)
        {
            if (_popTimers[i] <= 0f) continue;
            _popTimers[i] -= unscaledDeltaTime;
            float t = Mathf.Clamp01(_popTimers[i] / popDuration);    // 1 -> 0
            _icons[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, popScale, t);
        }
    }
}
