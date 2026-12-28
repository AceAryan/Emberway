using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Phase 8: a vertical list of menu items for the code-built menus (title, pause, settings, controls).
// Up/down moves, left/right adjusts items that have a value (volume, shake...), confirm runs the item.
// Call Tick() once per frame from the owning screen; it returns true if it used the input.
public class MenuList
{
    public class Item
    {
        public string Label;
        public Func<string> Value;
        public Action Confirm;
        public Action<int> Adjust;
        public Func<bool> Enabled;
        public Text Text;
        public bool IsEnabled => Enabled == null || Enabled();
    }

    private readonly RectTransform _root;
    private readonly List<Item> _items = new List<Item>();
    private readonly float _spacing, _width;
    private readonly int _fontSize;
    private readonly TextAnchor _align;
    // 5.6 Polish: a highlight bar that glides to the selected row, a bobbing ember cursor, a pop on change
    private RectTransform _highlight, _cursor;
    private float _highlightY;
    private int _shownIndex = -1;
    public int Index { get; set; }
    public RectTransform Root => _root;
    public int Count => _items.Count;

    public MenuList(Transform parent, Vector2 anchor, Vector2 position, float width, float spacing = 64f, int fontSize = 38,
                    TextAnchor align = TextAnchor.MiddleCenter)
    {
        _root = UIKit.Rect(parent, "List", anchor, position, new Vector2(width, 10f), new Vector2(0.5f, 1f));
        _width = width;
        _spacing = spacing;
        _fontSize = fontSize;
        _align = align;
        _highlight = UIKit.Rect(_root, "Highlight", new Vector2(0.5f, 1f), new Vector2(0f, -spacing * 0.5f),
                                new Vector2(width + 40f, spacing * 0.92f));
        UIKit.SelectFrame(_highlight);
        _cursor = UIKit.Rect(_highlight, "Cursor", new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(32f, 36f));
        Image cur = UIKit.Icon(_cursor, UIKit.Plain("cursor"));
        if (cur.sprite == null) cur.enabled = false;
    }

    public Item Add(string label, Action confirm = null, Func<string> value = null, Action<int> adjust = null, Func<bool> enabled = null)
    {
        var item = new Item { Label = label, Confirm = confirm, Value = value, Adjust = adjust, Enabled = enabled };
        RectTransform rt = UIKit.Rect(_root, label, new Vector2(0.5f, 1f), new Vector2(0f, -_items.Count * _spacing - _spacing * 0.5f),
                                      new Vector2(_width, _spacing));
        item.Text = UIKit.Label(rt, label, _fontSize, UIKit.Paper, _align);
        _items.Add(item);
        return item;
    }

    public void Clear()
    {
        foreach (Item i in _items) UnityEngine.Object.Destroy(i.Text.gameObject);
        _items.Clear();
        Index = 0;
        _shownIndex = -1;
    }

    public void SetActive(bool on) => _root.gameObject.SetActive(on);

    public bool Tick()
    {
        if (_items.Count == 0) return false;
        Vector2Int move = MenuInput.Move();
        bool used = false;
        if (move.y != 0)
        {
            for (int n = 0; n < _items.Count; n++)
            {
                Index = (Index - move.y + _items.Count) % _items.Count;
                if (_items[Index].IsEnabled) break;
            }
            Sfx.UI("menu_move", 0.5f);
            used = true;
        }
        Item cur = _items[Mathf.Clamp(Index, 0, _items.Count - 1)];
        if (move.x != 0 && cur.Adjust != null && cur.IsEnabled)
        {
            cur.Adjust(move.x);
            Sfx.UI("menu_move", 0.5f);
            used = true;
        }
        else if (MenuInput.Confirm() && cur.IsEnabled && cur.Confirm != null)
        {
            Sfx.UI("menu_select", 0.7f);
            cur.Confirm();
            used = true;
        }
        Refresh();
        Animate();
        return used;
    }

    private void Animate()
    {
        if (_highlight == null) return;
        float target = -Index * _spacing - _spacing * 0.5f;
        _highlightY = Mathf.Lerp(_highlightY, target, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime));
        _highlight.anchoredPosition = new Vector2(0f, _highlightY);
        _cursor.anchoredPosition = new Vector2(22f + Mathf.Sin(Time.unscaledTime * 6f) * 4f, 0f);
        for (int i = 0; i < _items.Count; i++)
        {
            Transform t = _items[i].Text.transform;
            t.localScale = Vector3.Lerp(t.localScale, Vector3.one, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        }
    }

    public void Refresh()
    {
        if (_highlight != null)
        {
            _highlight.gameObject.SetActive(_items.Count > 0);
            _highlight.SetAsFirstSibling();                       // behind the texts
            if (_shownIndex < 0) _highlightY = -Index * _spacing - _spacing * 0.5f;   // first show: no glide
            if (Index != _shownIndex && _shownIndex >= 0 && Index < _items.Count)
                _items[Index].Text.transform.localScale = Vector3.one * 1.08f;        // a little pop
            _shownIndex = Index;
            _highlight.anchoredPosition = new Vector2(0f, _highlightY);
        }
        for (int i = 0; i < _items.Count; i++)
        {
            Item it = _items[i];
            bool on = i == Index;
            string value = it.Value != null ? "   " + (it.Adjust != null && on ? "<  " + it.Value() + "  >" : it.Value()) : "";
            it.Text.text = it.Label + value;
            it.Text.color = !it.IsEnabled ? UIKit.Muted : on ? UIKit.Gold : UIKit.Paper;
        }
    }
}
