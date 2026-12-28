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
        return used;
    }

    public void Refresh()
    {
        for (int i = 0; i < _items.Count; i++)
        {
            Item it = _items[i];
            bool on = i == Index;
            string value = it.Value != null ? "   " + (it.Adjust != null && on ? "< " + it.Value() + " >" : it.Value()) : "";
            it.Text.text = (on ? "> " : "") + it.Label + value + (on && it.Value == null ? " <" : "");
            it.Text.color = !it.IsEnabled ? UIKit.Muted : on ? UIKit.Ember : UIKit.Paper;
        }
    }
}
