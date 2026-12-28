using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 5.6: the hearth's skill screen, Spider-Man-style. One tree at a time (tabs: Blade / Guard / Kindred), growing
// UPWARD from two roots to a capstone, with crossing links so there are several paths. Learned links glow gold.
//
//   Arrows / stick   move between nodes (left/right past the edge = next tree)
//   Tab, LB / RB     switch tree (Shift+Tab back)
//   Enter / A        learn                      R / Y   reset this tree (press twice)
//   Esc / B          back                       T / X   reset every tree (press twice)
// Rules live in SkillTree / SkillCatalog (pure, tested); this only shows them. Runs on unscaled time.
public class SkillTreeView
{
    private class Node
    {
        public SkillDef Def;
        public RectTransform Rt;
        public Image Frame, Icon;
        public Text Name, Sub;
        public float Punch;
    }

    private class Link
    {
        public Image Line;
        public SkillDef From, To;
    }

    private const float TierGap = 115f, ColumnGap = 370f, BaseY = -640f;
    private static readonly Vector2 NodeSize = new Vector2(316f, 88f), CapSize = new Vector2(360f, 100f);
    private static readonly Color Locked = new Color(0.5f, 0.48f, 0.55f, 1f);
    private static readonly Color LinkOff = new Color(0.35f, 0.32f, 0.4f, 1f);

    private readonly RectTransform _panel, _treeRoot, _select, _cursor;
    private readonly Image[] _tabFrames = new Image[3];
    private readonly Text[] _tabLabels = new Text[3];
    private readonly Text _sparks, _shards, _detailName, _detailBody, _detailStatus, _detailPath, _blurb;
    private readonly Image _shardIcon;
    private readonly Dictionary<string, Node> _nodes = new Dictionary<string, Node>();
    private readonly List<Link> _links = new List<Link>();
    private readonly List<(Image img, float t)> _bursts = new List<(Image, float)>();
    private readonly Sprite[] _emblems = new Sprite[3];

    private int _tree;
    private SkillDef _selected;
    private string _pendingReset;   // "tree" / "all" while waiting for the second press
    private float _confirmUntil;
    private string _flash;          // a one-off status line (refunds)
    private float _flashUntil;

    public SkillTreeView(Transform parent)
    {
        _panel = UIKit.Rect(parent, "Skills", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 920f));
        UIKit.Frame(_panel);
        UIKit.Label(UIKit.Rect(_panel, "Title", new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(600f, 60f)),
                    "Skills", 46, UIKit.Ember, TextAnchor.MiddleCenter, FontStyle.Bold);

        ProgressionArt art = ProgressionArt.Instance;
        var sparkRow = UIKit.Rect(_panel, "Sparks", new Vector2(0f, 1f), new Vector2(60f, -48f), new Vector2(360f, 50f), new Vector2(0f, 0.5f));
        UIKit.Icon(UIKit.Rect(sparkRow, "Icon", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(40f, 40f), new Vector2(0f, 0.5f)), art != null ? art.SparkIcon : null);
        _sparks = UIKit.Label(UIKit.Rect(sparkRow, "N", new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(300f, 50f), new Vector2(0f, 0.5f)),
                              "0", 36, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
        var shardRow = UIKit.Rect(_panel, "Shards", new Vector2(1f, 1f), new Vector2(-60f, -48f), new Vector2(420f, 50f), new Vector2(1f, 0.5f));
        _shardIcon = UIKit.Icon(UIKit.Rect(shardRow, "Icon", new Vector2(1f, 0.5f), Vector2.zero, new Vector2(44f, 40f), new Vector2(1f, 0.5f)), null);
        _shards = UIKit.Label(UIKit.Rect(shardRow, "N", new Vector2(1f, 0.5f), new Vector2(-56f, 0f), new Vector2(360f, 50f), new Vector2(1f, 0.5f)),
                              "", 26, UIKit.Paper, TextAnchor.MiddleRight);

        string[] emblemNames = { "blade", "guard", "kindred" };
        for (int i = 0; i < 3; i++)
        {
            _emblems[i] = UIKit.Plain(emblemNames[i]);
            var tab = UIKit.Rect(_panel, "Tab" + i, new Vector2(0.5f, 1f), new Vector2((i - 1) * 330f, -122f), new Vector2(310f, 66f));
            _tabFrames[i] = UIKit.SelectFrame(tab);
            UIKit.Icon(UIKit.Rect(tab, "Emblem", new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(44f, 44f), new Vector2(0f, 0.5f)), _emblems[i]);
            _tabLabels[i] = UIKit.Label(UIKit.Rect(tab, "Name", new Vector2(0f, 0.5f), new Vector2(76f, 0f), new Vector2(220f, 60f), new Vector2(0f, 0.5f)),
                                        "", 30, UIKit.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
        }
        _blurb = UIKit.Label(UIKit.Rect(_panel, "Blurb", new Vector2(0.5f, 1f), new Vector2(0f, -178f), new Vector2(1300f, 36f)),
                             "", 24, UIKit.Muted, TextAnchor.MiddleCenter, FontStyle.Italic);

        // the highlight sits BEHIND the nodes: only its glowing rim shows around the selected one
        _select = UIKit.Rect(_panel, "Select", new Vector2(0.5f, 1f), Vector2.zero, NodeSize + new Vector2(24f, 24f));
        UIKit.SelectFrame(_select).color = new Color(1f, 1f, 1f, 0.95f);
        _treeRoot = UIKit.Rect(_panel, "Tree", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1500f, 920f), new Vector2(0.5f, 1f));
        _cursor = UIKit.Rect(_panel, "Cursor", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(32f, 36f));
        UIKit.Icon(_cursor, UIKit.Plain("cursor"));

        var detail = UIKit.Rect(_panel, "Detail", new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(1400f, 150f), new Vector2(0.5f, 0f));
        UIKit.Box(detail, new Color(0f, 0f, 0f, 0.35f));
        _detailName = UIKit.Label(UIKit.Rect(detail, "Name", new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(700f, 46f), new Vector2(0f, 0.5f)),
                                  "", 34, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
        _detailStatus = UIKit.Label(UIKit.Rect(detail, "Status", new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(760f, 46f), new Vector2(1f, 0.5f)),
                                    "", 28, UIKit.Paper, TextAnchor.MiddleRight);
        _detailBody = UIKit.Label(UIKit.Rect(detail, "Body", new Vector2(0f, 1f), new Vector2(28f, -60f), new Vector2(1340f, 44f), new Vector2(0f, 1f)),
                                  "", 28, UIKit.Paper, TextAnchor.UpperLeft);
        _detailPath = UIKit.Label(UIKit.Rect(detail, "Path", new Vector2(0f, 0f), new Vector2(28f, 14f), new Vector2(1340f, 34f), new Vector2(0f, 0f)),
                                  "", 22, UIKit.Muted, TextAnchor.LowerLeft, FontStyle.Italic);
        UIKit.Label(UIKit.Rect(_panel, "Keys", new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(1440f, 30f), new Vector2(0.5f, 0f)),
                    "Arrows: choose    Tab: tree    Enter: learn    R: reset tree    T: reset all    Esc: back", 22, UIKit.Muted);

        BuildTree(0);
        _panel.gameObject.SetActive(false);
    }

    public bool IsOpen => _panel.gameObject.activeSelf;

    public void SetActive(bool on)
    {
        _panel.gameObject.SetActive(on);
        if (!on) return;
        _pendingReset = null;
        Refresh();
        SnapSelection();
    }

    // ---------------- building ----------------

    private void BuildTree(int tree)
    {
        _tree = tree;
        foreach (Transform child in _treeRoot) Object.Destroy(child.gameObject);
        _nodes.Clear();
        _links.Clear();
        foreach (var b in _bursts) if (b.img != null) Object.Destroy(b.img.gameObject);
        _bursts.Clear();

        SkillBranch branch = SkillCatalog.Trees[tree];
        var defs = new List<SkillDef>(SkillCatalog.InBranch(branch));

        // links first, so they sit behind the nodes
        foreach (SkillDef s in defs)
        {
            if (s.Parents == null) continue;
            foreach (string p in s.Parents)
            {
                SkillDef parent = SkillCatalog.Find(p);
                if (parent == null) continue;
                Vector2 a = PositionOf(parent, defs), b = PositionOf(s, defs);
                var rt = UIKit.Rect(_treeRoot, p + ">" + s.Id, new Vector2(0.5f, 1f), (a + b) * 0.5f, new Vector2(Vector2.Distance(a, b), 8f));
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
                _links.Add(new Link { Line = UIKit.Box(rt, LinkOff), From = parent, To = s });
            }
        }

        foreach (SkillDef s in defs)
        {
            Vector2 size = s.Capstone ? CapSize : NodeSize;
            var rt = UIKit.Rect(_treeRoot, s.Id, new Vector2(0.5f, 1f), PositionOf(s, defs), size);
            var n = new Node { Def = s, Rt = rt };
            n.Frame = UIKit.NodeFrame(rt, s.Capstone);
            n.Icon = UIKit.Icon(UIKit.Rect(rt, "Icon", new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(52f, 52f), new Vector2(0f, 0.5f)), _emblems[tree]);
            n.Name = UIKit.Label(UIKit.Rect(rt, "Name", new Vector2(0f, 0.5f), new Vector2(84f, 13f), new Vector2(size.x - 100f, 40f), new Vector2(0f, 0.5f)),
                                 s.Name, s.Capstone ? 30 : 27, UIKit.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            n.Sub = UIKit.Label(UIKit.Rect(rt, "Sub", new Vector2(0f, 0.5f), new Vector2(84f, -20f), new Vector2(size.x - 100f, 30f), new Vector2(0f, 0.5f)),
                                "", 20, UIKit.Muted, TextAnchor.MiddleLeft);
            _nodes[s.Id] = n;
        }
        if (_selected == null || _selected.Branch != branch) _selected = defs.Count > 0 ? defs[0] : null;
    }

    private static Vector2 PositionOf(SkillDef s, List<SkillDef> tree)
    {
        int count = 0;
        foreach (SkillDef o in tree) if (o.Tier == s.Tier) count++;
        float x = (s.Column - (count - 1) * 0.5f) * ColumnGap;
        return new Vector2(x, BaseY + s.Tier * TierGap);
    }

    // ---------------- input ----------------

    // Returns false when the player backs out.
    public bool Tick()
    {
        if (MenuInput.Back())
        {
            Sfx.UI("menu_back", 0.6f);
            return false;
        }
        int tab = TabInput();
        if (tab != 0) SwitchTree(tab, false);

        Vector2Int move = MenuInput.Move();
        if (move.y != 0) MoveVertical(move.y);
        else if (move.x != 0) MoveHorizontal(move.x);

        if (MenuInput.Confirm()) Learn();
        if (ResetTreePressed()) AskReset("tree");
        else if (ResetAllPressed()) AskReset("all");
        if (_pendingReset != null && Time.unscaledTime > _confirmUntil) { _pendingReset = null; RefreshDetail(); }

        Animate();
        return true;
    }

    private static int TabInput()
    {
        var k = UnityEngine.InputSystem.Keyboard.current;
        var g = UnityEngine.InputSystem.Gamepad.current;
        bool shift = k != null && k.shiftKey.isPressed;
        if (k != null && k.tabKey.wasPressedThisFrame) return shift ? -1 : 1;   // (E is Confirm in menus)
        if (g != null && g.leftShoulder.wasPressedThisFrame) return -1;
        if (g != null && g.rightShoulder.wasPressedThisFrame) return 1;
        return 0;
    }

    private static bool ResetTreePressed()
    {
        var k = UnityEngine.InputSystem.Keyboard.current;
        var g = UnityEngine.InputSystem.Gamepad.current;
        return (k != null && k.rKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame);
    }

    private static bool ResetAllPressed()
    {
        var k = UnityEngine.InputSystem.Keyboard.current;
        var g = UnityEngine.InputSystem.Gamepad.current;
        return (k != null && k.tKey.wasPressedThisFrame) || (g != null && g.buttonWest.wasPressedThisFrame);
    }

    private void SwitchTree(int dir, bool keepTier)
    {
        int tier = _selected != null ? _selected.Tier : 0;
        float x = _selected != null && _nodes.TryGetValue(_selected.Id, out Node cur) ? cur.Rt.anchoredPosition.x : 0f;
        BuildTree((_tree + dir + 3) % 3);
        _selected = Nearest(keepTier ? tier : 0, keepTier ? -dir * 9999f : x) ?? _selected;
        _pendingReset = null;
        Sfx.UI("menu_move", 0.6f);
        Refresh();
        SnapSelection();
    }

    private SkillDef Nearest(int tier, float x)
    {
        SkillDef best = null;
        float bestD = float.MaxValue;
        foreach (Node n in _nodes.Values)
        {
            if (n.Def.Tier != tier) continue;
            float d = Mathf.Abs(n.Rt.anchoredPosition.x - x);
            if (d < bestD) { bestD = d; best = n.Def; }
        }
        return best;
    }

    private void MoveVertical(int dir)
    {
        if (_selected == null) return;
        int tier = _selected.Tier + dir;
        if (tier < 0 || tier > 3) return;
        SkillDef next = Nearest(tier, _nodes[_selected.Id].Rt.anchoredPosition.x);
        if (next == null) return;
        _selected = next;
        Sfx.UI("menu_move", 0.5f);
        RefreshDetail();
    }

    private void MoveHorizontal(int dir)
    {
        if (_selected == null) return;
        float x = _nodes[_selected.Id].Rt.anchoredPosition.x;
        SkillDef best = null;
        float bestD = float.MaxValue;
        foreach (Node n in _nodes.Values)
        {
            if (n.Def.Tier != _selected.Tier) continue;
            float d = (n.Rt.anchoredPosition.x - x) * dir;
            if (d > 1f && d < bestD) { bestD = d; best = n.Def; }
        }
        if (best == null) { SwitchTree(dir, true); return; }   // past the edge: the next tree
        _selected = best;
        Sfx.UI("menu_move", 0.5f);
        RefreshDetail();
    }

    private void Learn()
    {
        if (_selected == null) return;
        bool had = Progress.Data.HasSkill(_selected.Id);
        SkillStatus result = Progress.BuySkill(_selected.Id);
        bool learned = result == SkillStatus.Owned && !had;
        Sfx.UI(learned ? "skill_buy" : "fizzle", 0.75f);
        if (learned)
        {
            Node n = _nodes[_selected.Id];
            n.Punch = 1f;
            Burst(n.Rt, _selected.Capstone ? 2.2f : 1.6f);
            if (_selected.Capstone) CameraShake.Shake(0.15f, 0.2f);
        }
        _pendingReset = null;
        Refresh();
    }

    private void AskReset(string what)
    {
        SkillBranch? branch = what == "tree" ? SkillCatalog.Trees[_tree] : (SkillBranch?)null;
        int value = SkillTree.RefundValue(Progress.Data, branch);
        if (value <= 0)
        {
            Flash(what == "tree" ? "Nothing learned in this tree yet." : "Nothing to reset yet.");
            Sfx.UI("fizzle", 0.6f);
            return;
        }
        if (_pendingReset == what && Time.unscaledTime <= _confirmUntil)
        {
            _pendingReset = null;
            int refunded = Progress.RefundSkills(branch);
            Sfx.UI("mend", 0.8f);
            foreach (Node n in _nodes.Values) if (branch == null || n.Def.Branch == branch) n.Punch = 0.6f;
            Flash($"Refunded {refunded} sparks. Choose a new path.");
            Refresh();
            return;
        }
        _pendingReset = what;
        _confirmUntil = Time.unscaledTime + 4f;
        Sfx.UI("menu_move", 0.7f);
        RefreshDetail();
    }

    private void Flash(string text)
    {
        _flash = text;
        _flashUntil = Time.unscaledTime + 3f;
        RefreshDetail();
    }

    // ---------------- drawing ----------------

    private void Refresh()
    {
        SaveData d = Progress.Data;
        _sparks.text = d.Sparks.ToString();
        int part = d.HeartShards % PlayerStats.ShardsPerHeart;
        ProgressionArt art = ProgressionArt.Instance;
        if (art != null && art.ShardIcons != null && art.ShardIcons.Length > part) _shardIcon.sprite = art.ShardIcons[part];
        _shards.text = $"Heart shards {part}/{PlayerStats.ShardsPerHeart}   Hearts {PlayerStats.From(d).MaxHealth}";

        for (int i = 0; i < 3; i++)
        {
            SkillBranch b = SkillCatalog.Trees[i];
            int total = 0;
            foreach (SkillDef _ in SkillCatalog.InBranch(b)) total++;
            _tabLabels[i].text = $"{SkillCatalog.TreeName(b)}  {SkillTree.OwnedIn(d, b)}/{total}";
            bool on = i == _tree;
            _tabFrames[i].color = on ? Color.white : new Color(1f, 1f, 1f, 0.15f);
            _tabLabels[i].color = on ? UIKit.Gold : UIKit.Muted;
        }
        _blurb.text = SkillCatalog.TreeBlurb(SkillCatalog.Trees[_tree]);

        foreach (Node n in _nodes.Values)
        {
            SkillStatus st = SkillTree.StatusOf(d, n.Def.Id);
            bool owned = st == SkillStatus.Owned, open = st == SkillStatus.Available || st == SkillStatus.TooExpensive;
            n.Frame.color = owned ? Color.white : open ? new Color(0.85f, 0.82f, 0.86f) : Locked;
            n.Icon.color = owned ? Color.white : open ? new Color(1f, 1f, 1f, 0.75f) : new Color(0.35f, 0.33f, 0.4f, 0.8f);
            n.Name.color = owned ? UIKit.Gold : open ? UIKit.Paper : UIKit.Muted;
            n.Sub.text = owned ? "Learned" : st switch
            {
                SkillStatus.Available => $"{n.Def.Cost} sparks",
                SkillStatus.TooExpensive => $"{n.Def.Cost} sparks",
                SkillStatus.NeedsStage => "The dragon must grow",
                SkillStatus.NeedsTree => $"Learn {n.Def.TreeGate} in this tree",
                SkillStatus.NeedsAbility => "Needs " + AbilityIds.DisplayName(n.Def.RequiresAbility.Value),
                _ => "Locked",
            };
            n.Sub.color = owned ? UIKit.Ember : st == SkillStatus.Available ? UIKit.Gold : UIKit.Muted;
        }
        foreach (Link l in _links)
        {
            bool lit = d.HasSkill(l.From.Id) && d.HasSkill(l.To.Id);
            bool reachable = d.HasSkill(l.From.Id);
            l.Line.color = lit ? new Color(1f, 0.8f, 0.35f) : reachable ? new Color(0.75f, 0.55f, 0.35f) : LinkOff;
        }
        RefreshDetail();
    }

    private void RefreshDetail()
    {
        if (_selected == null) return;
        SaveData d = Progress.Data;
        SkillStatus st = SkillTree.StatusOf(d, _selected.Id);
        _detailName.text = _selected.Name + (_selected.Capstone ? "   (capstone)" : "");
        _detailBody.text = _selected.Description;

        if (_pendingReset != null)
        {
            bool all = _pendingReset == "all";
            int value = SkillTree.RefundValue(d, all ? (SkillBranch?)null : SkillCatalog.Trees[_tree]);
            _detailStatus.text = $"Press {(all ? "T" : "R")} again to reset {(all ? "every tree" : SkillCatalog.TreeName(SkillCatalog.Trees[_tree]))}: +{value} sparks";
            _detailStatus.color = UIKit.Ember;
        }
        else if (_flash != null && Time.unscaledTime < _flashUntil)
        {
            _detailStatus.text = _flash;
            _detailStatus.color = UIKit.Gold;
        }
        else
        {
            _detailStatus.text = st switch
            {
                SkillStatus.Owned => "Learned",
                SkillStatus.Available => $"Learn: {_selected.Cost} sparks",
                SkillStatus.TooExpensive => $"Needs {_selected.Cost} sparks (you have {d.Sparks})",
                SkillStatus.NeedsSkill => "Learn a skill below it first",
                SkillStatus.NeedsAbility => "Needs the " + AbilityIds.DisplayName(_selected.RequiresAbility.Value) + " ability",
                SkillStatus.NeedsStage => $"Unlocks when the dragon grows (stage {_selected.StageGate})",
                SkillStatus.NeedsTree => $"Learn {_selected.TreeGate} skills in this tree first ({SkillTree.OwnedIn(d, _selected.Branch)}/{_selected.TreeGate})",
                _ => "",
            };
            _detailStatus.color = st == SkillStatus.Available ? UIKit.Gold : st == SkillStatus.Owned ? UIKit.Ember : UIKit.Muted;
        }

        if (_selected.Parents == null) _detailPath.text = "A root of the tree: always open.";
        else
        {
            var names = new List<string>();
            foreach (string p in _selected.Parents) names.Add(SkillCatalog.Find(p)?.Name ?? p);
            _detailPath.text = "Path: after " + string.Join(" or ", names);
        }
    }

    private void SnapSelection()
    {
        if (_selected == null || !_nodes.TryGetValue(_selected.Id, out Node n)) return;
        _select.anchoredPosition = n.Rt.anchoredPosition;
        _select.sizeDelta = n.Rt.sizeDelta + new Vector2(24f, 24f);
    }

    private void Animate()
    {
        float dt = Time.unscaledDeltaTime;
        if (_selected != null && _nodes.TryGetValue(_selected.Id, out Node sel))
        {
            float k = 1f - Mathf.Exp(-18f * dt);
            _select.anchoredPosition = Vector2.Lerp(_select.anchoredPosition, sel.Rt.anchoredPosition, k);
            _select.sizeDelta = Vector2.Lerp(_select.sizeDelta, sel.Rt.sizeDelta + new Vector2(24f, 24f), k);
            float bob = Mathf.Sin(Time.unscaledTime * 6f) * 5f;
            _cursor.anchoredPosition = _select.anchoredPosition + new Vector2(-_select.sizeDelta.x * 0.5f - 22f + bob, 0f);
        }

        // learned nodes breathe softly; a just-learned one punches out
        float breathe = 0.92f + 0.08f * Mathf.Sin(Time.unscaledTime * 2.4f);
        SaveData d = Progress.Data;
        foreach (Node n in _nodes.Values)
        {
            n.Punch = Mathf.Max(0f, n.Punch - dt * 3f);
            float s = 1f + 0.22f * n.Punch * n.Punch + (n.Def == _selected ? 0.04f : 0f);
            n.Rt.localScale = new Vector3(s, s, 1f);
            if (d.HasSkill(n.Def.Id)) n.Icon.color = new Color(1f, breathe, breathe * 0.9f, 1f);
        }

        for (int i = _bursts.Count - 1; i >= 0; i--)
        {
            var (img, t) = _bursts[i];
            t += dt / 0.45f;
            if (img == null || t >= 1f)
            {
                if (img != null) Object.Destroy(img.gameObject);
                _bursts.RemoveAt(i);
                continue;
            }
            _bursts[i] = (img, t);
            float e = 1f - (1f - t) * (1f - t);
            img.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, img.rectTransform.sizeDelta.x > 300f ? 1.9f : 1.6f, e);
            img.color = new Color(1f, 0.85f, 0.45f, 1f - t);
        }
    }

    private void Burst(RectTransform node, float scale)
    {
        var rt = UIKit.Rect(_treeRoot, "Burst", new Vector2(0.5f, 1f), node.anchoredPosition, node.sizeDelta * (scale / 1.6f));
        Image img = UIKit.SelectFrame(rt);
        _bursts.Add((img, 0f));
    }
}
