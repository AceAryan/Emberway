using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Phase 8: the options screen, shared by the title screen and the pause menu.
//   Volume (master, music, effects, ambience), screen shake, fullscreen, and Controls: rebind the keyboard keys
//   of each action (press the new key; Esc cancels), reset to defaults. Changes apply at once and are saved on Back.
public class SettingsPanel
{
    private static readonly (string action, string label)[] Rebindable =
    {
        ("Jump", "Jump"), ("Dash", "Dash"), ("Attack", "Attack"), ("Parry", "Parry"), ("Fireball", "Fireball"),
        ("Heal", "Ember Mend"), ("Interact", "Interact / Rest"), ("Map", "Map"),
    };

    private readonly RectTransform _panel, _main, _controls;
    private readonly MenuList _list, _keys;
    private readonly Text _hint;
    private InputActionRebindingExtensions.RebindingOperation _rebind;
    private bool _inControls;
    private int _openedFrame;

    public bool IsOpen => _panel.gameObject.activeSelf;

    public SettingsPanel(Transform canvas)
    {
        _panel = UIKit.Rect(canvas, "Settings", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 900f));
        UIKit.Frame(_panel);
        UIKit.Label(UIKit.Rect(_panel, "Title", new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(1000f, 70f)),
                    "Settings", 50, UIKit.Ember, TextAnchor.MiddleCenter, FontStyle.Bold);
        _hint = UIKit.Label(UIKit.Rect(_panel, "Hint", new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1000f, 40f)),
                            "", 24, UIKit.Muted, TextAnchor.MiddleCenter, FontStyle.Italic);

        _main = UIKit.Rect(_panel, "Main", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1000f, 700f), new Vector2(0.5f, 1f));
        _list = new MenuList(_main, new Vector2(0.5f, 1f), new Vector2(0f, -120f), 900f, 62f, 34);
        GameSettings s = Settings.Current;
        _list.Add("Master volume", null, () => GameSettings.Percent(Settings.Current.Master), d => { s.Master = GameSettings.Step(s.Master, d); Settings.Apply(); });
        _list.Add("Music", null, () => GameSettings.Percent(Settings.Current.Music), d => { s.Music = GameSettings.Step(s.Music, d); Settings.Apply(); });
        _list.Add("Effects", null, () => GameSettings.Percent(Settings.Current.Sfx), d => { s.Sfx = GameSettings.Step(s.Sfx, d); Settings.Apply(); Sfx.UI("hit", 0.6f); });
        _list.Add("Ambience", null, () => GameSettings.Percent(Settings.Current.Ambience), d => { s.Ambience = GameSettings.Step(s.Ambience, d); Settings.Apply(); });
        _list.Add("Screen shake", null, () => GameSettings.ShakeNames[Settings.Current.Shake],
                  d => { s.Shake = GameSettings.StepShake(s.Shake, d); Settings.Apply(); CameraShake.Shake(0.25f, 0.25f); });
        _list.Add("Fullscreen", () => Toggle(s), () => Settings.Current.Fullscreen ? "On" : "Off", _ => Toggle(s));
        _list.Add("Parry guide", () => ToggleGuide(s), () => Settings.Current.ParryGuide ? "On" : "Off", _ => ToggleGuide(s));
        _list.Add("Parry timing", null, () => ParryDifficulty.Names[Settings.Current.ParryDifficulty],
                  d => { s.ParryDifficulty = ParryDifficulty.Clamp(s.ParryDifficulty + d); _hint.text = ParryDifficulty.Describe(s.ParryDifficulty); });
        _list.Add("Controls", OpenControls, enabled: () => Settings.Actions != null);
        _list.Add("Back", Close);

        _controls = UIKit.Rect(_panel, "Controls", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1000f, 700f), new Vector2(0.5f, 1f));
        _keys = new MenuList(_controls, new Vector2(0.5f, 1f), new Vector2(0f, -110f), 900f, 56f, 32);
        foreach (var (action, label) in Rebindable)
        {
            string a = action;
            _keys.Add(label, () => StartRebind(a), () => KeyName(a));
        }
        _keys.Add("Reset to defaults", () => { Settings.ResetBindings(); _keys.Refresh(); });
        _keys.Add("Back", CloseControls);
        _controls.gameObject.SetActive(false);
        _panel.gameObject.SetActive(false);
    }

    // 5.6: the timing ring around attacks and the EARLY / LATE labels.
    private void ToggleGuide(GameSettings s)
    {
        s.ParryGuide = !s.ParryGuide;
        _list.Refresh();
    }

    private static void Toggle(GameSettings s)
    {
        s.Fullscreen = !s.Fullscreen;
        Settings.Apply();
    }

    public void Open()
    {
        _panel.gameObject.SetActive(true);
        _main.gameObject.SetActive(true);
        _controls.gameObject.SetActive(false);
        _inControls = false;
        _list.Index = 0;
        _list.Refresh();
        _hint.text = "Left / right to change   ·   Back saves";
        _openedFrame = Time.frameCount;
    }

    public void Close()
    {
        CancelRebind();
        Settings.Save();
        _panel.gameObject.SetActive(false);
    }

    // Returns false once the panel has closed.
    public bool Tick()
    {
        if (!IsOpen) return false;
        if (_rebind != null) return true;                         // waiting for a key
        if (Time.frameCount == _openedFrame) return true;
        if (_inControls)
        {
            if (MenuInput.Back()) { Sfx.UI("menu_back", 0.6f); CloseControls(); }
            else _keys.Tick();
        }
        else
        {
            if (MenuInput.Back()) { Sfx.UI("menu_back", 0.6f); Close(); }
            else _list.Tick();
        }
        return IsOpen;
    }

    private void OpenControls()
    {
        _inControls = true;
        _main.gameObject.SetActive(false);
        _controls.gameObject.SetActive(true);
        _keys.Index = 0;
        _keys.Refresh();
        _hint.text = "Confirm, then press the new key   ·   gamepad buttons stay as they are";
        _openedFrame = Time.frameCount;
    }

    private void CloseControls()
    {
        _inControls = false;
        _controls.gameObject.SetActive(false);
        _main.gameObject.SetActive(true);
        _hint.text = "Left / right to change   ·   Back saves";
        Settings.Save();
        _list.Refresh();
        _openedFrame = Time.frameCount;
    }

    // ---------------------------------------------------------------- rebinding

    private static int KeyboardBinding(InputAction action)
    {
        for (int i = 0; i < action.bindings.Count; i++)
        {
            InputBinding b = action.bindings[i];
            if (b.isComposite || b.isPartOfComposite) continue;
            if (!string.IsNullOrEmpty(b.groups) && b.groups.Contains("Keyboard")) return i;
        }
        return -1;
    }

    private static string KeyName(string actionName)
    {
        InputAction action = Settings.Actions != null ? Settings.Actions.FindAction(actionName) : null;
        if (action == null) return "-";
        int i = KeyboardBinding(action);
        return i < 0 ? "-" : action.GetBindingDisplayString(i);
    }

    private void StartRebind(string actionName)
    {
        InputAction action = Settings.Actions != null ? Settings.Actions.FindAction(actionName) : null;
        if (action == null) return;
        int index = KeyboardBinding(action);
        if (index < 0) return;
        bool wasEnabled = action.enabled;
        action.Disable();
        _hint.text = "Press a key for " + actionName + "   (Esc cancels)";
        _rebind = action.PerformInteractiveRebinding(index)
            .WithControlsHavingToMatchPath("<Keyboard>")
            .WithControlsHavingToMatchPath("<Mouse>")
            .WithControlsExcluding("<Mouse>/position")
            .WithControlsExcluding("<Mouse>/delta")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnMatchWaitForAnother(0.1f)
            .OnComplete(op => FinishRebind(action, wasEnabled, true))
            .OnCancel(op => FinishRebind(action, wasEnabled, false))
            .Start();
    }

    private void FinishRebind(InputAction action, bool wasEnabled, bool done)
    {
        _rebind?.Dispose();
        _rebind = null;
        if (wasEnabled) action.Enable();
        _hint.text = done ? "Saved." : "Cancelled.";
        Sfx.UI(done ? "menu_select" : "menu_back", 0.6f);
        if (done) Settings.Save();
        _keys.Refresh();
        _openedFrame = Time.frameCount;   // the key just pressed mustn't also confirm / go back
    }

    private void CancelRebind()
    {
        if (_rebind == null) return;
        _rebind.Cancel();
    }
}
