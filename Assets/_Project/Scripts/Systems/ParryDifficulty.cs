using System;

// 5.6: how forgiving the parry is (Settings → Parry timing). Pure C#, tested in ParryTimerTests.
//
//   Story    0.30 s perfect / 0.55 s window / 0.14 s late grace, any direction
//   Normal   0.20 / 0.40 / 0.08   (about Sekiro)
//   Hard     0.15 / 0.35 / 0.05
//   Extreme  0.10 / 0.30 / none, harsher spam penalty   (tighter than Nine Sols' ~0.13)
// Skills that widen the perfect window (PlayerStats.PerfectWindowBonus) add on top.
public static class ParryDifficulty
{
    public static readonly string[] Names = { "Story", "Normal", "Hard", "Extreme" };
    public const int Default = 1;

    public static int Clamp(int level) => Math.Max(0, Math.Min(Names.Length - 1, level));

    private static readonly float[] Perfect = { 0.30f, 0.20f, 0.15f, 0.10f };
    private static readonly float[] Window = { 0.55f, 0.40f, 0.35f, 0.30f };
    private static readonly float[] Late = { 0.14f, 0.08f, 0.05f, 0f };
    private static readonly float[] Spam = { 0.02f, 0.04f, 0.04f, 0.05f };

    public static float PerfectWindow(int level) => Perfect[Clamp(level)];

    // Writes the level's windows into the timer (bonus = perfect-window bonus from skills).
    public static void Tune(ParryTimer timer, int level, float bonus = 0f)
    {
        level = Clamp(level);
        timer.PerfectWindow = Perfect[level] + bonus;
        timer.Window = Math.Max(Window[level], timer.PerfectWindow + 0.1f);
        timer.LateGrace = Late[level];
        timer.SpamPenalty = Spam[level];
    }

    // Must Mira face the attack? Story mode forgives parrying with your back turned.
    public static bool Directional(int level) => Clamp(level) > 0;

    public static string Describe(int level) => Clamp(level) switch
    {
        0 => "Wide windows; parries work from any side",
        1 => "The intended timing",
        2 => "Tighter windows, less grace",
        _ => "No late grace. Good luck",
    };
}
