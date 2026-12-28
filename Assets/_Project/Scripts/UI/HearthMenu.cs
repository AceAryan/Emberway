using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Opens after resting at a hearth (Phase 6): spend sparks on skills, travel between hearths (Phase 8),
// or get up and go. Built in code, driven by MenuInput, runs with the game paused (unscaled time).
//
//   Main:   Skills / Travel / Leave
//   Skills: SkillTreeView: three trees with branching paths, gates and a free respec.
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
    private readonly List<Text> _mainItems = new List<Text>();
    private readonly List<string> _mainActions = new List<string>();
    private RectTransform _mainPanel;
    private SkillTreeView _skills;
    private float _prevTimeScale;
    private Action _onClosed;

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
        UIKit.Frame(_mainPanel);
        UIKit.Label(UIKit.Rect(_mainPanel, "Title", new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(560f, 60f)),
                    "Ember Hearth", 48, UIKit.Ember, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Label(UIKit.Rect(_mainPanel, "Sub", new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(560f, 40f)),
                    "Rested. Saved. The fire keeps your place.", 26, UIKit.Muted, TextAnchor.MiddleCenter, FontStyle.Italic);
        AddMain("Skills", "skills");
        if (TravelHandler != null) AddMain("Travel", "travel");
        AddMain("Leave", "leave");

        // ---- skills (5.6: Spider-Man-style trees with respec, UI/SkillTreeView.cs) ----
        _skills = new SkillTreeView(transform);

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
        _skills.SetActive(screen == Screen.Skills);
        RefreshMain();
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
        else if (!_skills.Tick()) Show(Screen.Main);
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

    private void RefreshMain()
    {
        for (int i = 0; i < _mainItems.Count; i++)
        {
            bool on = i == _mainIndex;
            _mainItems[i].color = on ? UIKit.Gold : UIKit.Muted;
            _mainItems[i].text = (on ? "> " : "") + _mainActions[i] switch { "skills" => "Skills", "travel" => "Travel", _ => "Leave" } + (on ? " <" : "");
        }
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
