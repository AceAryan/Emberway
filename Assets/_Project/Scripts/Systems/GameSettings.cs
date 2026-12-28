using System;

// Phase 8: the player's options (pure + [Serializable] for JsonUtility). Stored apart from the save slots,
// so they apply to every slot and to the title screen. Settings (Core/Settings.cs) loads, applies and saves them.
[Serializable]
public class GameSettings
{
    public float Master = 1f;
    public float Music = 0.7f;
    public float Sfx = 0.9f;
    public float Ambience = 0.5f;
    public int Shake = 2;              // 0 off, 1 low, 2 full
    public bool Fullscreen = true;
    public bool ParryGuide = true;     // 5.6: timing ring + early/late labels
    public int ParryDifficulty = 1;    // 5.6: Story, Normal, Hard, Extreme (Systems/ParryDifficulty.cs)
    public string Bindings = "";       // InputActionAsset.SaveBindingOverridesAsJson()

    public static readonly string[] ShakeNames = { "Off", "Low", "Full" };

    public float ShakeIntensity => Shake <= 0 ? 0f : Shake == 1 ? 0.5f : 1f;

    // Volumes move in 10 % steps and stay in 0..1; shake cycles within its range.
    public static float Step(float value, int dir) => (float)Math.Round(Math.Max(0.0, Math.Min(1.0, value + dir * 0.1)), 1);
    public static int StepShake(int value, int dir) => Math.Max(0, Math.Min(ShakeNames.Length - 1, value + dir));

    public GameSettings Sanitized()
    {
        Master = Clamp01(Master); Music = Clamp01(Music); Sfx = Clamp01(Sfx); Ambience = Clamp01(Ambience);
        Shake = Math.Max(0, Math.Min(ShakeNames.Length - 1, Shake));
        ParryDifficulty = global::ParryDifficulty.Clamp(ParryDifficulty);
        Bindings ??= "";
        return this;
    }

    private static float Clamp01(float v) => float.IsNaN(v) ? 1f : Math.Max(0f, Math.Min(1f, v));

    public static string Percent(float v) => $"{(int)Math.Round(v * 100)}%";
}
