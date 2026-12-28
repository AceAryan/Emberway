using NUnit.Framework;

// Parry timing rules (Systems/ParryTimer). Defaults: perfect 0.2, window 0.4, rearm 0.15, late grace 0.08.
public class ParryTimerTests
{
    private static ParryTimer NewTimer() => new ParryTimer();

    [Test]
    public void HitSoonAfterPress_IsPerfect()
    {
        var p = NewTimer();
        Assert.IsTrue(p.TryStart(10f));
        Assert.AreEqual(ParryResult.Perfect, p.Resolve(10.1f));
    }

    [Test]
    public void LateHitInsideWindow_IsImperfect()
    {
        var p = NewTimer();
        p.TryStart(10f);
        Assert.AreEqual(ParryResult.Imperfect, p.Resolve(10.25f));
    }

    [Test]
    public void HitAfterWindow_IsNotAParry()
    {
        var p = NewTimer();
        p.TryStart(10f);
        Assert.AreEqual(ParryResult.None, p.Resolve(10.45f));
        Assert.IsFalse(p.IsActive);
    }

    [Test]
    public void EarlyPress_CanBeCorrectedByPressingAgain()
    {
        var p = NewTimer();
        p.TryStart(10f);                       // too early
        Assert.IsFalse(p.TryStart(10.1f), "still re-arming");
        Assert.IsTrue(p.TryStart(10.2f), "re-armed: second press allowed");
        Assert.AreEqual(ParryResult.Perfect, p.Resolve(10.3f), "one whiff barely shrinks the window");
    }

    [Test]
    public void Mashing_ShrinksThePerfectWindow()
    {
        var p = NewTimer();
        float t = 10f;
        for (int i = 0; i < 5; i++, t += 0.16f) p.TryStart(t);
        Assert.Less(p.CurrentPerfectWindow, 0.1f);
        Assert.GreaterOrEqual(p.CurrentPerfectWindow, p.MinPerfectWindow);
    }

    [Test]
    public void PenaltyIsForgottenAfterAPause()
    {
        var p = NewTimer();
        p.TryStart(10f);
        p.TryStart(10.2f);
        p.TryStart(10.4f);
        p.Tick(11f);
        Assert.IsTrue(p.TryStart(12.5f));
        Assert.AreEqual(p.PerfectWindow, p.CurrentPerfectWindow, 1e-5f);
    }

    [Test]
    public void SuccessfulParry_RearmsQuickly()
    {
        var p = NewTimer();
        p.TryStart(10f);
        p.Resolve(10.05f);
        Assert.IsTrue(p.TryStart(10.12f), "combo: next swing can be parried right away");
    }

    [Test]
    public void LatePress_IsPerfect_AndRearms()
    {
        var p = NewTimer();
        Assert.IsTrue(p.CanStartWithin(10f, p.LateGrace));
        Assert.AreEqual(ParryResult.Perfect, p.ResolveLate(10f));
        Assert.IsFalse(p.IsActive);
        Assert.IsTrue(p.TryStart(10.06f), "re-armed for the next swing");
    }

    [Test]
    public void LateGrace_NotOfferedWhileReArming()
    {
        var p = NewTimer();
        p.TryStart(10f);
        p.Tick(10.5f);                                   // whiffed; ready again at 10.15
        Assert.IsTrue(p.CanStartWithin(10.1f, p.LateGrace));
        var q = NewTimer();
        q.TryStart(10f);
        Assert.IsFalse(q.CanStartWithin(10f, 0.08f), "just pressed: re-arming for 0.15 s");
    }

    // ---------------- 5.6 difficulty presets ----------------

    [Test]
    public void Difficulty_PresetsGetStricter()
    {
        var t = new ParryTimer();
        float last = float.MaxValue;
        for (int level = 0; level < ParryDifficulty.Names.Length; level++)
        {
            ParryDifficulty.Tune(t, level);
            Assert.Less(t.PerfectWindow, last);
            Assert.Greater(t.Window, t.PerfectWindow);
            last = t.PerfectWindow;
        }
        Assert.AreEqual(0f, t.LateGrace, "Extreme has no late grace");
    }

    [Test]
    public void Difficulty_SkillBonusAddsOn_AndStoryIsNotDirectional()
    {
        var t = new ParryTimer();
        ParryDifficulty.Tune(t, 1, 0.05f);
        Assert.AreEqual(0.25f, t.PerfectWindow, 1e-4f);
        Assert.IsFalse(ParryDifficulty.Directional(0));
        Assert.IsTrue(ParryDifficulty.Directional(3));
        Assert.AreEqual(3, ParryDifficulty.Clamp(9));
    }

    [Test]
    public void Difficulty_NormalMatchesTheTimerDefaults()
    {
        var t = new ParryTimer();
        float perfect = t.PerfectWindow, window = t.Window, late = t.LateGrace;
        ParryDifficulty.Tune(t, ParryDifficulty.Default);
        Assert.AreEqual(perfect, t.PerfectWindow, 1e-4f);
        Assert.AreEqual(window, t.Window, 1e-4f);
        Assert.AreEqual(late, t.LateGrace, 1e-4f);
    }
}
