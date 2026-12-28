using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Opens after resting at a hearth (Phase 6): spend sparks on skills, travel between hearths (Phase 8),
// or get up and go. Built in code, driven by MenuInput, runs with the game paused (unscaled time).
//
//   Main:   Skills / Travel / Leave
//   Skills: 4 branches x 3 skills; each needs the one above it (and some an ability); confirm buys.
public class HearthMenu : MonoBehaviour
{
    public static bool IsOpen => _instance != null;
    private static HearthMenu _instance;

    // Phase 8 plugs fast travel in here: returns false if there's nowhere to go yet.
    public static Func<string, bool> TravelHandler;

    private enum Screen { Main, Skills }

    private Screen _screen;
    private string _hearthId;
    private int _mainIndex;
    private Vector2Int _skillCursor;           // x = branch, y = tier
    private readonly List<Text> _mainItems = new List<Text>();
    private readonly List<string> _mainActions = new List<string>();
    private RectTransform _mainPanel, _skillPanel;
    private readonly Dictionary<Vector2Int, (Image box, Text label)> _nodes = new Dictionary<Vector2Int, (Image, Text)>();
    private Text _detailName, _detailBody, _detailStatus, _sparksLabel, _shardsLabel, _abilitiesLabel;
    private Image _shardIcon;
    private float _prevTimeScale;
    private Action _onClosed;

    private static readonly SkillBranch[] Branches = { SkillBranch.Blade, SkillBranch.Guard, SkillBranch.Ember, SkillBranch.Fire };

    public static void Open(string hearthId, Action onClosed = null)
    {
        if (_instance != null) return;
        var go = new GameObject("HearthMenu");
        _instance = go.AddComponent<HearthMenu>();
        _instance._hearthId = hearthId;
        _instance._onClosed = onClosed;
        _instance.Build();
    }

    private void Build()
    {
        _prevTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        UIKit.MakeCanvas(gameObject, 950);
        UIKit.Box(UIKit.Stretch(transform, "Dim"), UIKit.Dim);

        // ---- main ----
        _mainPanel = UIKit.Rect(transform, "Main", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 470f));
        UIKit.Box(_mainPanel, UIKit.Panel);
        UIKit.Label(UIKit.Rect(_mainPanel, "Title", new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(560f, 60f)),
                    "Ember Hearth", 48, UIKit.Ember, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Label(UIKit.Rect(_mainPanel, "Sub", new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(560f, 40f)),
                    "Rested. Saved. The fire keeps your place.", 26, UIKit.Muted, TextAnchor.MiddleCenter, FontStyle.Italic);
        AddMain("Skills", "skills");
        if (TravelHandler != null) AddMain("Travel", "travel");
        AddMain("Leave", "leave");

        // ---- skills ----
        _skillPanel = UIKit.Rect(transform, "Skills", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 860f));
        UIKit.Box(_skillPanel, UIKit.Panel);
        UIKit.Label(UIKit.Rect(_skillPanel, "Title", new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1400f, 60f)),
                    "Skills", 48, UIKit.Ember, TextAnchor.MiddleCenter, FontStyle.Bold);
        ProgressionArt art = ProgressionArt.Instance;
        var sparkRow = UIKit.Rect(_skillPanel, "Sparks", new Vector2(0f, 1f), new Vector2(60f, -50f), new Vector2(360f, 50f), new Vector2(0f, 0.5f));
        UIKit.Icon(UIKit.Rect(sparkRow, "Icon", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(40f, 40f), new Vector2(0f, 0.5f)), art != null ? art.SparkIcon : null);
        _sparksLabel = UIKit.Label(UIKit.Rect(sparkRow, "N", new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(300f, 50f), new Vector2(0f, 0.5f)),
                                   "0", 36, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
        var shardRow = UIKit.Rect(_skillPanel, "Shards", new Vector2(1f, 1f), new Vector2(-60f, -50f), new Vector2(360f, 50f), new Vector2(1f, 0.5f));
        _shardIcon = UIKit.Icon(UIKit.Rect(shardRow, "Icon", new Vector2(1f, 0.5f), Vector2.zero, new Vector2(44f, 40f), new Vector2(1f, 0.5f)), null);
        _shardsLabel = UIKit.Label(UIKit.Rect(shardRow, "N", new Vector2(1f, 0.5f), new Vector2(-56f, 0f), new Vector2(300f, 50f), new Vector2(1f, 0.5f)),
                                   "", 28, UIKit.Paper, TextAnchor.MiddleRight);
        for (int b = 0; b < Branches.Length; b++)
        {
            float x = -540f + b * 360f;
            UIKit.Label(UIKit.Rect(_skillPanel, Branches[b] + "Head", new Vector2(0.5f, 1f), new Vector2(x, -140f), new Vector2(320f, 40f)),
                        Branches[b].ToString().ToUpperInvariant(), 28, UIKit.Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            int tier = 0;
            foreach (SkillDef s in SkillCatalog.InBranch(Branches[b]))
            {
                var node = UIKit.Rect(_skillPanel, s.Id, new Vector2(0.5f, 1f), new Vector2(x, -220f - tier * 120f), new Vector2(300f, 90f));
                Image box = UIKit.Box(node, Color.white);
                Text label = UIKit.Label(UIKit.Stretch(node, "Name"), s.Name, 30, UIKit.Paper);
                _nodes[new Vector2Int(b, tier)] = (box, label);
                if (tier > 0)   // connector line to the skill above
                    UIKit.Box(UIKit.Rect(_skillPanel, s.Id + "Link", new Vector2(0.5f, 1f), new Vector2(x, -220f - tier * 120f + 75f), new Vector2(6f, 30f)), UIKit.Muted);
                tier++;
            }
        }
        var detail = UIKit.Rect(_skillPanel, "Detail", new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1400f, 200f), new Vector2(0.5f, 0f));
        UIKit.Box(detail, new Color(0f, 0f, 0f, 0.35f));
        _detailName = UIKit.Label(UIKit.Rect(detail, "Name", new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(900f, 50f), new Vector2(0f, 0.5f)),
                                  "", 36, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
        _detailStatus = UIKit.Label(UIKit.Rect(detail, "Status", new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(500f, 50f), new Vector2(1f, 0.5f)),
                                    "", 30, UIKit.Paper, TextAnchor.MiddleRight);
        _detailBody = UIKit.Label(UIKit.Rect(detail, "Body", new Vector2(0f, 1f), new Vector2(30f, -70f), new Vector2(1340f, 70f), new Vector2(0f, 1f)),
                                  "", 30, UIKit.Paper, TextAnchor.UpperLeft);
        _abilitiesLabel = UIKit.Label(UIKit.Rect(detail, "Abilities", new Vector2(0f, 0f), new Vector2(30f, 24f), new Vector2(1340f, 40f), new Vector2(0f, 0f)),
                                      "", 24, UIKit.Muted, TextAnchor.LowerLeft, FontStyle.Italic);
        UIKit.Label(UIKit.Rect(_skillPanel, "Keys", new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(1400f, 30f), new Vector2(0.5f, 0f)),
                    "Arrows / stick: choose     Enter / A: learn     Esc / B: back", 22, UIKit.Muted);

        Sfx.UI("menu_open", 0.7f);
        Show(Screen.Main);
    }

    private void AddMain(string text, string action)
    {
        int i = _mainItems.Count;
        Text t = UIKit.Label(UIKit.Rect(_mainPanel, text, new Vector2(0.5f, 1f), new Vector2(0f, -190f - i * 80f), new Vector2(460f, 64f)),
                             text, 40, UIKit.Paper);
        _mainItems.Add(t);
        _mainActions.Add(action);
    }

    private void Show(Screen screen)
    {
        _screen = screen;
        _mainPanel.gameObject.SetActive(screen == Screen.Main);
        _skillPanel.gameObject.SetActive(screen == Screen.Skills);
        RefreshMain();
        RefreshSkills();
    }

    private void Update()
    {
        Vector2Int move = MenuInput.Move();
        if (_screen == Screen.Main)
        {
            if (move.y != 0)
            {
                _mainIndex = (_mainIndex - move.y + _mainItems.Count) % _mainItems.Count;
                Sfx.UI("menu_move", 0.5f);
                RefreshMain();
            }
            if (MenuInput.Confirm()) ChooseMain(_mainActions[_mainIndex]);
            else if (MenuInput.Back()) Close();
        }
        else
        {
            if (move != Vector2Int.zero)
            {
                _skillCursor.x = (_skillCursor.x + move.x + Branches.Length) % Branches.Length;
                _skillCursor.y = Mathf.Clamp(_skillCursor.y - move.y, 0, 2);
                Sfx.UI("menu_move", 0.5f);
                RefreshSkills();
            }
            if (MenuInput.Confirm()) Buy();
            else if (MenuInput.Back())
            {
                Sfx.UI("menu_back", 0.6f);
                Show(Screen.Main);
            }
        }
    }

    private void ChooseMain(string action)
    {
        Sfx.UI("menu_select", 0.7f);
        switch (action)
        {
            case "skills": Show(Screen.Skills); break;
            case "travel":
                if (TravelHandler != null && TravelHandler(_hearthId)) Close(false);
                break;
            default: Close(); break;
        }
    }

    private SkillDef Selected
    {
        get
        {
            int tier = 0;
            foreach (SkillDef s in SkillCatalog.InBranch(Branches[_skillCursor.x]))
                if (tier++ == _skillCursor.y) return s;
            return null;
        }
    }

    private void Buy()
    {
        SkillDef s = Selected;
        if (s == null) return;
        bool had = Progress.Data.HasSkill(s.Id);
        SkillStatus result = Progress.BuySkill(s.Id);
        Sfx.UI(result == SkillStatus.Owned && !had ? "skill_buy" : "fizzle", 0.7f);
        RefreshSkills();
    }

    private void RefreshMain()
    {
        for (int i = 0; i < _mainItems.Count; i++)
        {
            bool on = i == _mainIndex;
            _mainItems[i].color = on ? UIKit.Gold : UIKit.Muted;
            _mainItems[i].text = (on ? "> " : "") + _mainActions[i] switch { "skills" => "Skills", "travel" => "Travel", _ => "Leave" } + (on ? " <" : "");
        }
    }

    private void RefreshSkills()
    {
        SaveData d = Progress.Data;
        _sparksLabel.text = d.Sparks.ToString();
        int shards = d.HeartShards;
        ProgressionArt art = ProgressionArt.Instance;
        int part = shards % PlayerStats.ShardsPerHeart;
        if (art != null && art.ShardIcons != null && art.ShardIcons.Length > part) _shardIcon.sprite = art.ShardIcons[part];
        _shardsLabel.text = $"Heart shards {part}/{PlayerStats.ShardsPerHeart}   Hearts {PlayerStats.From(d).MaxHealth}";

        foreach (var kv in _nodes)
        {
            int tier = 0;
            SkillDef s = null;
            foreach (SkillDef x in SkillCatalog.InBranch(Branches[kv.Key.x])) if (tier++ == kv.Key.y) s = x;
            SkillStatus st = SkillTree.StatusOf(d, s.Id);
            bool sel = kv.Key == _skillCursor;
            kv.Value.box.color = st == SkillStatus.Owned ? new Color(0.55f, 0.24f, 0.12f, 1f)
                               : st == SkillStatus.Available ? new Color(0.22f, 0.18f, 0.2f, 1f)
                               : new Color(0.12f, 0.1f, 0.12f, 1f);
            if (sel) kv.Value.box.color = Color.Lerp(kv.Value.box.color, UIKit.Ember, 0.45f);
            kv.Value.label.color = st == SkillStatus.Owned ? UIKit.Gold : st == SkillStatus.Available || st == SkillStatus.TooExpensive ? UIKit.Paper : UIKit.Muted;
            kv.Value.label.text = (sel ? "> " : "") + s.Name + (sel ? " <" : "");
        }

        SkillDef cur = Selected;
        if (cur == null) return;
        SkillStatus status = SkillTree.StatusOf(d, cur.Id);
        _detailName.text = cur.Name;
        _detailBody.text = cur.Description;
        _detailStatus.text = status switch
        {
            SkillStatus.Owned => "Learned",
            SkillStatus.Available => $"Learn: {cur.Cost} sparks",
            SkillStatus.TooExpensive => $"Needs {cur.Cost} sparks",
            SkillStatus.NeedsSkill => "First learn " + SkillCatalog.Find(cur.Requires).Name,
            SkillStatus.NeedsAbility => "Needs the " + AbilityIds.DisplayName(cur.RequiresAbility.Value) + " ability",
            _ => "",
        };
        _detailStatus.color = status == SkillStatus.Available ? UIKit.Gold : status == SkillStatus.Owned ? UIKit.Ember : UIKit.Muted;
        var owned = new List<string>();
        foreach (Ability a in (Ability[])Enum.GetValues(typeof(Ability)))
            if (d.HasAbility(a)) owned.Add(AbilityIds.DisplayName(a));
        _abilitiesLabel.text = "Dragon's gifts: " + (owned.Count > 0 ? string.Join(", ", owned) : "none yet");
    }

    private void Close(bool sound = true)
    {
        if (sound) Sfx.UI("menu_back", 0.6f);
        Time.timeScale = _prevTimeScale <= 0f ? 1f : _prevTimeScale;
        _instance = null;
        Destroy(gameObject);
        _onClosed?.Invoke();
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }
}
