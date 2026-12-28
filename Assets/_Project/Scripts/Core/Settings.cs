using UnityEngine;
using UnityEngine.InputSystem;

// Phase 8: loads, applies and saves the player's GameSettings (PlayerPrefs, one JSON string; shared by all slots).
//   Settings.Current        the live options
//   Settings.Apply()        push volumes, screen shake, fullscreen and key bindings to the game
//   Settings.Save()         Apply + write
// Key bindings are applied to whichever InputActionAsset registers itself (the player's PlayerInput in Core,
// the title screen's copy of the asset), via Settings.UseActions.
public static class Settings
{
    private const string Key = "Emberway.Settings";
    private static GameSettings _current;
    private static InputActionAsset _actions;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _current = null;
        _actions = null;
    }

    public static GameSettings Current => _current ??= Load();

    public static InputActionAsset Actions => _actions;

    private static GameSettings Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        GameSettings s = null;
        if (!string.IsNullOrEmpty(json))
        {
            try { s = JsonUtility.FromJson<GameSettings>(json); }
            catch (System.ArgumentException) { s = null; }
        }
        return (s ?? new GameSettings()).Sanitized();
    }

    public static void Save()
    {
        if (_actions != null) Current.Bindings = _actions.SaveBindingOverridesAsJson();
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current.Sanitized()));
        PlayerPrefs.Save();
        Apply();
    }

    public static void Apply()
    {
        GameSettings s = Current;
        AudioListener.volume = s.Master;
        AudioManager a = AudioManager.Instance;
        if (a != null) a.SetVolumes(s.Music, s.Sfx, s.Ambience);
        CameraShake.Intensity = s.ShakeIntensity;
        if (!Application.isEditor && Screen.fullScreen != s.Fullscreen) Screen.fullScreen = s.Fullscreen;
    }

    // Called by whoever owns the input asset; applies the saved key bindings to it.
    public static void UseActions(InputActionAsset actions)
    {
        _actions = actions;
        if (actions == null) return;
        actions.RemoveAllBindingOverrides();
        if (!string.IsNullOrEmpty(Current.Bindings))
        {
            try { actions.LoadBindingOverridesFromJson(Current.Bindings); }
            catch (System.Exception e) { Debug.LogWarning($"[Settings] Bad key bindings ignored: {e.Message}"); }
        }
    }

    public static void ResetBindings()
    {
        _actions?.RemoveAllBindingOverrides();
        Current.Bindings = "";
        Save();
    }
}
